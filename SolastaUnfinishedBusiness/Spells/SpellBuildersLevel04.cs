using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using UnityEngine;
using UnityEngine.AddressableAssets;
using static ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.ConditionDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionConditionAffinitys;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using Resources = SolastaUnfinishedBusiness.Properties.Resources;

namespace SolastaUnfinishedBusiness.Spells;

internal static partial class SpellBuilders
{
    #region Brain Bulwark

    internal static SpellDefinition BuildBrainBulwark()
    {
        const string NAME = "BrainBulwark";

        var conditionBrainBulwark = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionBlessed)
            .SetPossessive()
            .SetFeatures(
                DamageAffinityPsychicResistance,
                ConditionAffinityFrightenedImmunity,
                ConditionAffinityFrightenedFearImmunity,
                ConditionAffinityMindControlledImmunity,
                ConditionAffinityMindDominatedImmunity,
                ConditionAffinityDemonicInfluenceImmunity,
                FeatureDefinitionConditionAffinityBuilder
                    .Create("ConditionAffinityInsaneImmunity")
                    .SetGuiPresentation($"Condition{NAME}", Category.Condition, Gui.NoLocalization)
                    .SetConditionAffinityType(ConditionAffinityType.Immunity)
                    .SetConditionType(ConditionInsane)
                    .AddToDB())
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.BrainBulwark, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Defense)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel,
                        additionalTargetsPerIncrement: 1)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionBrainBulwark, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(DispelMagic)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Faithful Hound

    internal static SpellDefinition BuildFaithfulHound()
    {
        const string NAME = "FaithfulHound";

        var sprite = Sprites.GetSprite(NAME, Resources.FaithfulHound, 128);

        var proxyFaithfulHound = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxyArcaneSword, $"Proxy{NAME}")
            .SetGuiPresentation(Category.Proxy, Gui.NoLocalization, sprite)
            .SetPortrait(sprite)
            .SetActionId(ExtraActionId.ProxyHoundWeapon)
            .SetAttackMethod(ProxyAttackMethod.CasterSpellAbility, DamageTypePiercing, DieType.D8, 4)
            .SetAdditionalFeatures(FeatureDefinitionSenses.SenseDarkvision, FeatureDefinitionSenses.SenseTruesight16)
            .SetCanMove(false, false)
            .AddToDB();

        proxyFaithfulHound.attackParticle = new AssetReference();
        proxyFaithfulHound.prefabReference = MonsterDefinitions.FeyWolf.MonsterPresentation.malePrefabReference;

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 8)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetSummonEffectProxyForm(proxyFaithfulHound)
                            .Build())
                    .SetParticleEffectParameters(DispelMagic)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Gravity Sinkhole

    internal static SpellDefinition BuildGravitySinkhole()
    {
        const string NAME = "GravitySinkhole";

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.GravitySinkhole, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Distance, 24, TargetType.Sphere, 4)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Constitution,
                        true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.DragToOrigin, 3)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypeForce, 5, DieType.D10)
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .Build())
                    .SetParticleEffectParameters(Shatter)
                    .Build())
            .AddCustomSubFeatures(ForcePushOrDragFromEffectPoint.Marker)
            .AddToDB();

        return spell;
    }

    #endregion

    #region Psychic Lance

    internal static SpellDefinition BuildPsychicLance()
    {
        const string NAME = "PsychicLance";

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.PsychicLance, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEnchantment)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Defense)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetSavingThrowData(false, AttributeDefinitions.Intelligence, true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypePsychic, 7, DieType.D6)
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(ConditionDefinitions.ConditionIncapacitated,
                                ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(PowerWordStun)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Staggering Smite

    internal static SpellDefinition BuildStaggeringSmite()
    {
        const string NAME = "StaggeringSmite";

        var conditionStaggeringSmiteEnemy = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Enemy")
            .SetGuiPresentation(Category.Condition, ConditionDazzled)
            .SetSpecialDuration(DurationType.Round, 1)
            .AddFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create($"CombatAffinity{NAME}")
                    .SetGuiPresentation(NAME, Category.Spell, Gui.NoLocalization)
                    .SetMyAttackAdvantage(AdvantageType.Disadvantage)
                    .AddToDB(),
                FeatureDefinitionAbilityCheckAffinityBuilder
                    .Create($"AbilityCheckAffinity{NAME}")
                    .SetGuiPresentation(NAME, Category.Spell, Gui.NoLocalization)
                    .BuildAndSetAffinityGroups(
                        CharacterAbilityCheckAffinity.Disadvantage, AttributeDefinitions.AbilityScoreNames)
                    .AddToDB(),
                FeatureDefinitionActionAffinityBuilder
                    .Create($"ActionAffinity{NAME}")
                    .SetGuiPresentationNoContent(true)
                    .SetAllowedActionTypes(reaction: false)
                    .AddToDB())
            .AddToDB();

        var additionalDamageStaggeringSmite = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{NAME}")
            .SetGuiPresentation(NAME, Category.Spell)
            .SetNotificationTag(NAME)
            .SetAttackModeOnly()
            .SetRequiredProperty(RestrictedContextRequiredProperty.MeleeWeapon)
            .SetDamageDice(DieType.D6, 4)
            .SetSpecificDamageType(DamageTypePsychic)
            .SetSavingThrowData(
                EffectDifficultyClassComputation.SpellCastingFeature,
                EffectSavingThrowType.None,
                AttributeDefinitions.Wisdom)
            .AddConditionOperation(
                new ConditionOperationDescription
                {
                    operation = ConditionOperationDescription.ConditionOperation.Add,
                    conditionDefinition = conditionStaggeringSmiteEnemy,
                    hasSavingThrow = true,
                    saveAffinity = EffectSavingThrowType.Negates
                })
            .SetImpactParticleReference(Maze.EffectDescription.EffectParticleParameters.effectParticleReference)
            .AddToDB();

        var conditionStaggeringSmite = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(NAME, Category.Spell, ConditionBrandingSmite)
            .SetPossessive()
            .SetFeatures(additionalDamageStaggeringSmite)
            .SetSpecialInterruptions(ExtraConditionInterruption.AttacksWithMeleeAndDamages)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(BrandingSmite, NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.StaggeringSmite, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    // .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionStaggeringSmite))
                    .SetParticleEffectParameters(Maze)
                    .SetEffectEffectParameters(new AssetReference())
                    .Build())
            .AddToDB();

        SmiteSpells2024Context.SmiteSpells.Add(spell);
        SmiteSpells2024Context.SmiteDamages.Add(additionalDamageStaggeringSmite);
        SmiteSpells2024Context.SmiteConditions.Add(conditionStaggeringSmite);

        return spell;
    }

    #endregion

    #region Psionic Blast

    internal static SpellDefinition BuildPsionicBlast()
    {
        const string NAME = "PsionicBlast";

        var conditionDazed = ConditionDefinitionBuilder
            .Create(ConditionDazzled, $"Condition{NAME}")
            .SetOrUpdateGuiPresentation(NAME, Category.Spell)
            .SetPossessive()
            .SetParentCondition(ConditionDazzled)
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create($"MovementAffinity{NAME}")
                    .SetGuiPresentationNoContent(true)
                    .SetBaseSpeedMultiplicativeModifier(0.5f)
                    .AddToDB())
            .AddToDB();

        conditionDazed.GuiPresentation.description = Gui.EmptyContent;

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.PsionicBlast, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
                    .SetTargetingData(Side.All, RangeType.Self, 6, TargetType.Cone, 6)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetSavingThrowData(false, AttributeDefinitions.Intelligence, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .ExcludeCaster()
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypePsychic, 5, DieType.D8)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionDazed, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(Fear)
                    .SetCasterEffectParameters(ViciousMockery)
                    .SetImpactEffectParameters(PowerMagebaneWarcry)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Sickening Radiance

    internal static SpellDefinition BuildSickeningRadiance()
    {
        const string NAME = "SickeningRadiance";

        var proxy = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxyIndomitableLight, $"Proxy{NAME}")
            .SetGuiPresentation(NAME, Category.Spell, Gui.NoLocalization)
            .AddToDB();

        proxy.addLightSource = true;
        proxy.lightSourceForm.brightRange = 0;
        proxy.lightSourceForm.dimAdditionalRange = 6;
        proxy.lightSourceForm.color = new Color(0.5f, 0.7f, 0.3f, 1.0f);

        var conditionExhausted1 = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Exhausted1")
            .SetGuiPresentation(Category.Condition, ConditionLethargic)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .SetSilent(Silent.WhenRemoved)
            .SetSpecialDuration(DurationType.Minute, 10)
            .SetFeatures(FeatureDefinitionAbilityCheckAffinitys.AbilityCheckAffinityConditionExhausted)
            .SetConditionParticleReference(ConditionHopeless)
            .AddToDB();

        var conditionExhausted2 = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Exhausted2")
            .SetGuiPresentation(Category.Condition, ConditionLethargic)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .SetSilent(Silent.WhenRemoved)
            .SetSpecialDuration(DurationType.Minute, 10)
            .SetFeatures(
                FeatureDefinitionAbilityCheckAffinitys.AbilityCheckAffinityConditionExhausted,
                FeatureDefinitionMovementAffinitys.MovementAffinityConditionSlowed)
            .SetConditionParticleReference(ConditionHopeless)
            .AddToDB();

        var combatAffinityExhausted3 = FeatureDefinitionCombatAffinityBuilder
            .Create($"CombatAffinity{NAME}Exhausted3")
            .SetGuiPresentation($"Condition{NAME}Exhausted3", Category.Condition, Gui.NoLocalization)
            .SetMyAttackAdvantage(AdvantageType.Disadvantage)
            .AddToDB();

        var savingThrowAffinityExhausted3 = FeatureDefinitionSavingThrowAffinityBuilder
            .Create($"SavingThrowAffinity{NAME}Exhausted3")
            .SetGuiPresentation($"Condition{NAME}Exhausted3", Category.Condition, Gui.NoLocalization)
            .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false, AttributeDefinitions.AbilityScoreNames)
            .AddToDB();

        var conditionExhausted3 = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Exhausted3")
            .SetGuiPresentation(Category.Condition, ConditionLethargic)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .SetSilent(Silent.WhenRemoved)
            .SetSpecialDuration(DurationType.Minute, 10)
            .SetFeatures(
                FeatureDefinitionAbilityCheckAffinitys.AbilityCheckAffinityConditionExhausted,
                FeatureDefinitionMovementAffinitys.MovementAffinityConditionSlowed,
                combatAffinityExhausted3,
                savingThrowAffinityExhausted3)
            .SetConditionParticleReference(ConditionHopeless)
            .AddToDB();

        var attributeModifierExhausted4 = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifier{NAME}Exhausted4")
            .SetGuiPresentationNoContent(true)
            .SetAddConditionAmount(AttributeDefinitions.HitPoints)
            .AddToDB();

        var conditionExhausted4 = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Exhausted4")
            .SetGuiPresentation(Category.Condition, ConditionLethargic)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .SetSilent(Silent.WhenRemoved)
            .SetSpecialDuration(DurationType.Minute, 10)
            .SetFixedAmount(1)
            .SetFeatures(
                FeatureDefinitionAbilityCheckAffinitys.AbilityCheckAffinityConditionExhausted,
                FeatureDefinitionMovementAffinitys.MovementAffinityConditionSlowed,
                combatAffinityExhausted3,
                savingThrowAffinityExhausted3,
                attributeModifierExhausted4)
            .SetConditionParticleReference(ConditionHopeless)
            .AddToDB();

        var conditionExhausted5 = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Exhausted5")
            .SetGuiPresentation(Category.Condition, ConditionLethargic)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .SetSilent(Silent.WhenRemoved)
            .SetSpecialDuration(DurationType.Minute, 10)
            .SetFixedAmount(1)
            .SetFeatures(
                FeatureDefinitionAbilityCheckAffinitys.AbilityCheckAffinityConditionExhausted,
                FeatureDefinitionMovementAffinitys.MovementAffinityConditionRestrained,
                combatAffinityExhausted3,
                savingThrowAffinityExhausted3,
                attributeModifierExhausted4)
            .SetConditionParticleReference(ConditionHopeless)
            .AddToDB();

        ConditionDefinition[] conditionsExhausted =
        [
            conditionExhausted1,
            conditionExhausted2,
            conditionExhausted3,
            conditionExhausted4,
            conditionExhausted5
        ];

        var conditionSickenedRadiance = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionBaned)
            .SetConditionType(ConditionType.Detrimental)
            .SetPossessive()
            .SetSpecialDuration(DurationType.Minute, 10)
            .SetFeatures(
                FeatureDefinitionConditionAffinityBuilder
                    .Create($"ConditionAffinity{NAME}")
                    .SetGuiPresentation($"Condition{NAME}", Category.Condition, Gui.NoLocalization)
                    .SetConditionType(ConditionInvisibleBase)
                    .SetConditionAffinityType(ConditionAffinityType.Immunity)
                    .AddToDB())
            .AddCustomSubFeatures(new OnConditionAddedOrRemovedSickeningRadiance(conditionsExhausted))
            .AddToDB();

        conditionSickenedRadiance.silentWhenRefreshed = true;

        var conditionMark = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Mark")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddCustomSubFeatures(
                new OnConditionAddedOrRemovedSickeningRadianceSelf(conditionSickenedRadiance, conditionsExhausted))
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.SickeningRadiance, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.All, RangeType.Distance, 24, TargetType.Sphere, 6)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Constitution,
                        true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetRecurrentEffect(RecurrentEffect.OnEnter | RecurrentEffect.OnTurnStart)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetDamageForm(DamageTypeRadiant, 4, DieType.D10)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionSickenedRadiance, ConditionForm.ConditionOperation.Add)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetSummonEffectProxyForm(proxy)
                            .Build(),
                        EffectFormBuilder.ConditionForm(conditionMark, ConditionForm.ConditionOperation.Add, true,
                            true))
                    .SetCasterEffectParameters(GuardianOfFaith)
                    .SetImpactEffectParameters(PowerSymbolOfHopelessness)
                    .Build())
            .AddToDB();

        return spell;
    }

    private sealed class OnConditionAddedOrRemovedSickeningRadianceSelf(
        ConditionDefinition conditionSickenedRadiance,
        params ConditionDefinition[] conditionsExhausted) : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // empty
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            var locationCharacterService = ServiceRepository.GetService<IGameLocationCharacterService>();
            var contenders =
                Gui.Battle?.AllContenders ??
                locationCharacterService.PartyCharacters.Union(locationCharacterService.GuestCharacters);

            foreach (var contender in contenders)
            {
                var rulesetContender = contender.RulesetActor;

                if (contender.RulesetCharacter.TryGetConditionOfCategoryAndType(
                        AttributeDefinitions.TagEffect, conditionSickenedRadiance.Name, out var activeCondition) &&
                    activeCondition.SourceGuid == rulesetCondition.SourceGuid)
                {
                    rulesetContender.RemoveCondition(activeCondition);
                }

                foreach (var conditionExhausted in conditionsExhausted)
                {
                    if (contender.RulesetCharacter.TryGetConditionOfCategoryAndType(
                            AttributeDefinitions.TagEffect, conditionExhausted.Name, out var exhaustedCondition) &&
                        exhaustedCondition.SourceGuid == rulesetCondition.SourceGuid)
                    {
                        rulesetContender.RemoveCondition(exhaustedCondition);
                    }
                }
            }
        }
    }

    private sealed class OnConditionAddedOrRemovedSickeningRadiance(params ConditionDefinition[] conditionsExhausted)
        : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter rulesetTarget, RulesetCondition rulesetCondition)
        {
            var rulesetCaster = EffectHelpers.GetCharacterByGuid(rulesetCondition.SourceGuid);

            if (rulesetCaster?.ConcentratedSpell == null)
            {
                return;
            }

            rulesetCondition.RemainingRounds = rulesetCaster.ConcentratedSpell.RemainingRounds;

            HandleExhaustedCondition(rulesetCaster, rulesetTarget, rulesetCondition.RemainingRounds);

            var effectGuid = rulesetCaster.ConcentratedSpell.Guid;

            if (rulesetTarget is not (RulesetCharacterHero or RulesetCharacterMonster) ||
                rulesetTarget.PersonalLightSource?.EffectGuid == effectGuid)
            {
                return;
            }

            var visibilityService = ServiceRepository.GetService<IGameLocationVisibilityService>();
            var lightSourceForm = FaerieFire.EffectDescription
                .GetFirstFormOfType(EffectForm.EffectFormType.LightSource).LightSourceForm;

            var rulesetLightSource = new RulesetLightSource(new Color(0, 0.6f, 0), 0, 1,
                lightSourceForm.GraphicsPrefabAssetGUID,
                LightSourceType.Basic,
                rulesetCondition.effectDefinitionName,
                rulesetTarget.Guid,
                effectGuid: effectGuid);

            var target = GameLocationCharacter.GetFromActor(rulesetTarget);

            visibilityService.AddCharacterLightSource(target, rulesetLightSource);
        }

        public void OnConditionRemoved(RulesetCharacter rulesetTarget, RulesetCondition rulesetCondition)
        {
            var rulesetCaster = EffectHelpers.GetCharacterByGuid(rulesetCondition.SourceGuid);

            if (rulesetCaster?.ConcentratedSpell == null)
            {
                return;
            }

            var effectGuid = rulesetCaster.ConcentratedSpell.Guid;

            if (rulesetTarget is not (RulesetCharacterHero or RulesetCharacterMonster) ||
                rulesetTarget.PersonalLightSource?.EffectGuid != effectGuid)
            {
                return;
            }

            var visibilityService = ServiceRepository.GetService<IGameLocationVisibilityService>();
            var target = GameLocationCharacter.GetFromActor(rulesetTarget);

            visibilityService.RemoveCharacterLightSource(target, rulesetTarget.PersonalLightSource);
        }

        private void HandleExhaustedCondition(
            RulesetCharacter rulesetCaster, RulesetCharacter rulesetTarget, int remainingRounds)
        {
            var amount = 0;
            var conditionName = string.Empty;

            if (rulesetTarget.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionsExhausted[4].Name, out var exhaustedCondition5) &&
                exhaustedCondition5.SourceGuid == rulesetCaster.Guid)
            {
                rulesetTarget.SustainDamage(1000, "DamagePure", false, rulesetCaster.Guid, null, out _);
            }
            else if (rulesetTarget.TryGetConditionOfCategoryAndType(
                         AttributeDefinitions.TagEffect, conditionsExhausted[3].Name, out var exhaustedCondition4) &&
                     exhaustedCondition4.SourceGuid == rulesetCaster.Guid)
            {
                conditionName = conditionsExhausted[4].Name;

                rulesetTarget.RemoveCondition(exhaustedCondition4);
            }
            else if (rulesetTarget.TryGetConditionOfCategoryAndType(
                         AttributeDefinitions.TagEffect, conditionsExhausted[2].Name, out var exhaustedCondition3) &&
                     exhaustedCondition3.SourceGuid == rulesetCaster.Guid)
            {
                amount = -rulesetTarget.GetAttribute(AttributeDefinitions.HitPoints).BaseValue / 2;
                conditionName = conditionsExhausted[3].Name;

                rulesetTarget.RemoveCondition(exhaustedCondition3);
            }
            else if (rulesetTarget.TryGetConditionOfCategoryAndType(
                         AttributeDefinitions.TagEffect, conditionsExhausted[1].Name, out var exhaustedCondition2) &&
                     exhaustedCondition2.SourceGuid == rulesetCaster.Guid)
            {
                conditionName = conditionsExhausted[2].Name;

                rulesetTarget.RemoveCondition(exhaustedCondition2);
            }
            else if (rulesetTarget.TryGetConditionOfCategoryAndType(
                         AttributeDefinitions.TagEffect, conditionsExhausted[0].Name, out var exhaustedCondition1) &&
                     exhaustedCondition1.SourceGuid == rulesetCaster.Guid)
            {
                conditionName = conditionsExhausted[1].Name;

                rulesetTarget.RemoveCondition(exhaustedCondition1);
            }
            else
            {
                conditionName = conditionsExhausted[0].Name;
            }

            if (rulesetTarget is RulesetCharacterMonster rulesetMonster &&
                (rulesetMonster.MonsterDefinition == MonsterDefinitions.ShamblingMound_MonsterDefinition ||
                 rulesetMonster.MonsterDefinition == MonsterDefinitions.ShamblingMound_MonsterDefinition_POI_ONLY ||
                 rulesetMonster.MonsterDefinition.CharacterFamily == CharacterFamilyDefinitions.Construct.Name ||
                 rulesetMonster.MonsterDefinition.CharacterFamily == CharacterFamilyDefinitions.Elemental.Name ||
                 rulesetMonster.MonsterDefinition.CharacterFamily == CharacterFamilyDefinitions.Undead.Name))
            {
                return;
            }

            if (conditionName != string.Empty)
            {
                rulesetTarget.InflictCondition(
                    conditionName,
                    DurationType.Round,
                    remainingRounds,
                    TurnOccurenceType.EndOfTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetCaster.guid,
                    rulesetCaster.CurrentFaction.Name,
                    1,
                    conditionName,
                    amount,
                    0,
                    0);
            }
        }
    }

    #endregion

    #region Vitriolic Sphere

    internal static SpellDefinition BuildVitriolicSphere()
    {
        const string NAME = "VitriolicSphere";

        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}")
            .SetGuiPresentation(NAME, Category.Spell, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeAcid, 5, DieType.D4))
                    .SetImpactEffectParameters(VenomousSpike)
                    .Build())
            .AddToDB();

        var conditionVitriolicSphere = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionAcidArrowed)
            .SetConditionType(ConditionType.Detrimental)
            // don't know why but setting end of turn on spell make it finish at end of source turn instead
            .SetSpecialDuration()
            .AddCustomSubFeatures(new OnConditionAddedOrRemovedVitriolicSphere(power))
            .SetConditionParticleReference(ConditionOnAcidPilgrim)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.VitriolicSphere, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Distance, 24, TargetType.Sphere, 4)
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 2)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeAcid, 10, DieType.D4)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionVitriolicSphere, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetCasterEffectParameters(AcidSplash)
                    .SetImpactEffectParameters(AcidArrow)
                    .Build())
            .AddToDB();

        spell.EffectDescription.EffectParticleParameters.zoneParticleReference =
            Shatter.EffectDescription.EffectParticleParameters.zoneParticleReference;

        return spell;
    }

    private sealed class OnConditionAddedOrRemovedVitriolicSphere(FeatureDefinitionPower power)
        : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter rulesetCharacter, RulesetCondition rulesetCondition)
        {
            // empty
        }

        public void OnConditionRemoved(RulesetCharacter rulesetCharacter, RulesetCondition rulesetCondition)
        {
            var rulesetCaster = EffectHelpers.GetCharacterByGuid(rulesetCondition.SourceGuid);
            var caster = GameLocationCharacter.GetFromActor(rulesetCaster);
            var character = GameLocationCharacter.GetFromActor(rulesetCharacter);
            var usablePower = PowerProvider.Get(power, rulesetCaster);

            caster.MyExecuteActionSpendPower(usablePower, character);
        }
    }

    #endregion

    #region Aura of Life

    internal static SpellDefinition BuildAuraOfLife()
    {
        // kept name for backward compatibility
        const string NAME = "AuraOfVitality";

        var conditionAffinityLifeDrained = FeatureDefinitionConditionAffinityBuilder
            .Create($"ConditionAffinity{NAME}LifeDrained")
            .SetGuiPresentationNoContent(true)
            .SetConditionAffinityType(ConditionAffinityType.Immunity)
            .SetConditionType(ConditionLifeDrained)
            .AddToDB();

        var conditionAuraOfVitality = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionHeroism)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(
                conditionAffinityLifeDrained,
                DamageAffinityNecroticResistance)
            .AddCustomSubFeatures(
                new CharacterBeforeTurnStartListenerAuraOfVitality(),
                // need to keep this condition when hero is downed, so it can stand up on it's next turn
                new ForceConditionCategory(AttributeDefinitions.TagCombat))
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.AuraOfLife, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Sphere, 6)
                    .SetRecurrentEffect(
                        RecurrentEffect.OnActivation | RecurrentEffect.OnEnter | RecurrentEffect.OnTurnStart)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionAuraOfVitality))
                    .SetParticleEffectParameters(DivineWord)
                    .Build())
            .AddToDB();

        return spell;
    }

    private sealed class CharacterBeforeTurnStartListenerAuraOfVitality : ICharacterBeforeTurnStartListener
    {
        public void OnCharacterBeforeTurnStarted(GameLocationCharacter locationCharacter)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            if (rulesetCharacter.CurrentHitPoints == 0)
            {
                rulesetCharacter.StabilizeAndGainHitPoints(1);
            }
        }
    }

    #endregion

    #region Aura of Perseverance

    internal static SpellDefinition BuildAuraOfPerseverance()
    {
        const string NAME = "AuraOfPerseverance";

        var conditionAffinityDiseased = FeatureDefinitionConditionAffinityBuilder
            .Create($"ConditionAffinity{NAME}Diseased")
            .SetGuiPresentationNoContent(true)
            .SetConditionAffinityType(ConditionAffinityType.Immunity)
            .SetConditionType(ConditionDefinitions.ConditionDiseased)
            .AddToDB();

        var conditionAuraOfPerseverance = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionHeroism)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(conditionAffinityDiseased, DamageAffinityPoisonResistance)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.AuraOfPerseverance, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Sphere, 6)
                    .SetRecurrentEffect(
                        RecurrentEffect.OnActivation | RecurrentEffect.OnEnter | RecurrentEffect.OnTurnStart)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionAuraOfPerseverance))
                    .SetParticleEffectParameters(DivineWord)
                    .Build())
            .AddToDB();

        conditionAuraOfPerseverance.AddCustomSubFeatures(new ModifySavingThrowAuraOfPerseverance(spell));

        return spell;
    }

    private sealed class ModifySavingThrowAuraOfPerseverance(SpellDefinition spellDefinition)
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
            if (effectForms.Any(x =>
                    x.FormType == EffectForm.EffectFormType.Condition
                    && (x.ConditionForm.ConditionDefinition.IsSubtypeOf(ConditionDefinitions.ConditionBlinded.Name)
                        || x.ConditionForm.ConditionDefinition.IsSubtypeOf(ConditionDefinitions.ConditionCharmed.Name)
                        || x.ConditionForm.ConditionDefinition.IsSubtypeOf(ConditionDefinitions.ConditionDeafened.Name)
                        || x.ConditionForm.ConditionDefinition.IsSubtypeOf(
                            ConditionDefinitions.ConditionFrightened.Name)
                        || x.ConditionForm.ConditionDefinition.IsSubtypeOf(ConditionDefinitions.ConditionParalyzed.Name)
                        || x.ConditionForm.ConditionDefinition.IsSubtypeOf(ConditionDefinitions.ConditionPoisoned.Name)
                        || x.ConditionForm.ConditionDefinition.IsSubtypeOf(ConditionDefinitions.ConditionStunned
                            .Name))))
            {
                advantageTrends.Add(
                    new TrendInfo(1, FeatureSourceType.Spell, spellDefinition.Name, spellDefinition));
            }
        }
    }

    #endregion

    #region Blessing of Rime

    internal static SpellDefinition BuildBlessingOfRime()
    {
        const string NAME = "BlessingOfRime";

        var conditionBlessingOfRime = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionBlessed)
            .SetPossessive()
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.BlessingOfRime, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.IndividualsUnique, 3)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(conditionBlessingOfRime),
                        EffectFormBuilder
                            .Create()
                            .SetTempHpForm(0, DieType.D8, 3)
                            .Build())
                    .SetParticleEffectParameters(RayOfFrost)
                    .SetEffectEffectParameters(PowerDomainElementalIceLance)
                    .Build())
            .AddToDB();

        conditionBlessingOfRime.AddCustomSubFeatures(new CustomBehaviorBlessingOfRime(spell));

        return spell;
    }

    private sealed class CustomBehaviorBlessingOfRime(
        // ReSharper disable once SuggestBaseTypeForParameterInConstructor
        SpellDefinition spellDefinition)
        : IRollSavingThrowInitiated, IOnConditionAddedOrRemoved, ICharacterTurnStartListener
    {
        // required to ensure the behavior will still work after loading a save
        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            rulesetCharacter.DamageReceived -= DamageReceivedHandler;
            rulesetCharacter.DamageReceived += DamageReceivedHandler;
        }

        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            target.DamageReceived += DamageReceivedHandler;
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            target.DamageReceived -= DamageReceivedHandler;
        }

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
            if (abilityScoreName == AttributeDefinitions.Constitution)
            {
                advantageTrends.Add(
                    new TrendInfo(1, FeatureSourceType.Spell, spellDefinition.Name, spellDefinition));
            }
        }

        private static void DamageReceivedHandler(
            RulesetActor target,
            int damage,
            string damageType,
            ulong sourceGuid,
            RollInfo rollInfo)
        {
            if (target is RulesetCharacter rulesetCharacter &&
                rulesetCharacter.TemporaryHitPoints <= damage)
            {
                rulesetCharacter.RemoveAllConditionsOfCategoryAndType(
                    AttributeDefinitions.TagEffect, "ConditionBlessingOfRime");
            }
        }
    }

    #endregion

    #region Elemental Bane

    internal static SpellDefinition BuildElementalBane()
    {
        const string NAME = "ElementalBane";

        var conditionMark = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Mark")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        var sprite = Sprites.GetSprite(NAME, Resources.ElementalBane, 128);
        var subSpells = new List<SpellDefinition>();
        var conditionEffects = new List<BaseDefinition>
        {
            ConditionOnAcidPilgrim,
            PowerDomainElementalHeraldOfTheElementsCold,
            ConditionOnFire,
            ConditionDefinitions.ConditionParalyzed,
            PowerDomainElementalHeraldOfTheElementsThunder
        };
        var current = 0;

        foreach (var (damageType, magicEffect) in DamagesAndEffects)
        {
            if (damageType == DamageTypePoison)
            {
                continue;
            }

            var damageTitle = Gui.Localize($"Tooltip/&Tag{damageType}Title");
            var title = Gui.Format("Condition/&ConditionElementalBaneTitle", damageTitle);
            var description = Gui.Format("Condition/&ConditionElementalBaneDescription", damageTitle);

            var power = FeatureDefinitionPowerBuilder
                .Create($"Power{NAME}{damageType}")
                .SetGuiPresentation(title, Gui.NoLocalization)
                .SetUsesFixed(ActivationTime.NoCost)
                .SetShowCasting(false)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                        .SetEffectForms(EffectFormBuilder.DamageForm(damageType, 2, DieType.D6))
                        .SetImpactEffectParameters(magicEffect)
                        .Build())
                .AddToDB();

            power.GuiPresentation.hidden = true;

            var condition = ConditionDefinitionBuilder
                .Create($"Condition{NAME}{damageType}")
                .SetGuiPresentation(title, description, ConditionRestrictedInsideMagicCircle)
                .SetPossessive()
                .SetConditionType(ConditionType.Detrimental)
                .AddCustomSubFeatures(new CustomBehaviorElementalBane(damageType, power, conditionMark))
                .SetConditionParticleReference(conditionEffects[current++])
                .AddToDB();

            var spell = SpellDefinitionBuilder
                .Create(NAME + damageType)
                .SetGuiPresentation(title, Gui.NoLocalization)
                .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
                .SetSpellLevel(4)
                .SetCastingTime(ActivationTime.Action)
                .SetMaterialComponent(MaterialComponentType.Mundane)
                .SetVerboseComponent(true)
                .SetSomaticComponent(true)
                .SetVocalSpellSameType(VocalSpellSemeType.Attack)
                .SetRequiresConcentration(true)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Minute, 1)
                        .SetTargetingData(Side.Enemy, RangeType.Distance, 18, TargetType.IndividualsUnique)
                        .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                            EffectDifficultyClassComputation.SpellCastingFeature)
                        .SetEffectForms(
                            EffectFormBuilder
                                .Create()
                                .HasSavingThrow(EffectSavingThrowType.Negates)
                                .SetConditionForm(condition, ConditionForm.ConditionOperation.Add)
                                .Build())
                        .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel,
                            additionalTargetsPerIncrement: 1)
                        .SetCasterEffectParameters(magicEffect)
                        .SetEffectEffectParameters(magicEffect)
                        .Build())
                .AddToDB();

            subSpells.Add(spell);
        }

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(NAME, Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetRequiresConcentration(true)
            .SetSubSpells([..subSpells])
            // UI Only
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 18, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel,
                        additionalTargetsPerIncrement: 1)
                    .Build())
            .AddToDB();
    }

    private sealed class CustomBehaviorElementalBane(
        string damageType,
        FeatureDefinitionPower powerElementalBane,
        ConditionDefinition conditionMark)
        : IModifyDamageAffinity, IOnConditionAddedOrRemoved, ICharacterTurnStartListener
    {
        // required to ensure the behavior will still work after loading a save
        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            rulesetCharacter.DamageReceived -= DamageReceivedHandler;
            rulesetCharacter.DamageReceived += DamageReceivedHandler;
        }

        public void ModifyDamageAffinity(RulesetActor defender, RulesetActor attacker, List<FeatureDefinition> features)
        {
            features.RemoveAll(x =>
                x is IDamageAffinityProvider damageAffinityProvider &&
                damageAffinityProvider.DamageType == damageType &&
                damageAffinityProvider.DamageAffinityType is DamageAffinityType.Resistance);
        }

        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            target.DamageReceived += DamageReceivedHandler;
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            target.DamageReceived -= DamageReceivedHandler;
        }

        private void DamageReceivedHandler(
            RulesetActor rulesetDefender,
            int damage,
            string receivedDamageType,
            ulong sourceGuid,
            RollInfo rollInfo)
        {
            if (receivedDamageType != damageType)
            {
                return;
            }

            var defender = GameLocationCharacter.GetFromActor(rulesetDefender);

            if (defender == null ||
                rulesetDefender.HasConditionOfCategoryAndType(AttributeDefinitions.TagEffect, conditionMark.Name))
            {
                return;
            }

            var rulesetAttacker = EffectHelpers.GetCharacterByGuid(sourceGuid);
            var attacker = GameLocationCharacter.GetFromActor(rulesetAttacker);

            rulesetAttacker.LogCharacterActivatesAbility(string.Empty, "Feedback/&AdditionalDamageElementalBaneLine");
            rulesetDefender.InflictCondition(
                conditionMark.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfSourceTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                conditionMark.Name,
                0,
                0,
                0);

            var usablePower = PowerProvider.Get(powerElementalBane, rulesetAttacker);

            attacker.MyExecuteActionSpendPower(usablePower, defender);
        }
    }

    #endregion

    #region Forest Guardian

    internal static SpellDefinition BuildForestGuardian()
    {
        const string NAME = "ForestGuardian";

        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamageBeast{NAME}")
            .SetGuiPresentationNoContent(true)
            .SetNotificationTag($"Beast{NAME}")
            .SetRequiredProperty(RestrictedContextRequiredProperty.MeleeWeapon)
            .SetDamageDice(DieType.D6, 1)
            .SetSpecificDamageType(DamageTypeForce)
            .AddToDB();

        var conditionBeast = ConditionDefinitionBuilder
            .Create($"ConditionBeast{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionRangerHideInPlainSight)
            .SetPossessive()
            .SetFeatures(
                additionalDamage,
                FeatureDefinitionMovementAffinitys.MovementAffinityCarriedByWind,
                FeatureDefinitionSenses.SenseDarkvision24)
            .CopyParticleReferences(PowerRangerSwiftBladeBattleFocus)
            .AddToDB();

        conditionBeast.AddCustomSubFeatures(new ModifyAttackActionModifierBeast(conditionBeast));

        var spellBeast = SpellDefinitionBuilder
            .Create($"Beast{NAME}")
            .SetGuiPresentation(Category.Spell)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Defense)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionBeast))
                    .SetParticleEffectParameters(AnimalShapes)
                    .Build())
            .AddToDB();

        var conditionHindered = ConditionDefinitionBuilder
            .Create(ConditionRestrainedByMagicalArrow, $"ConditionHindered{NAME}")
            .SetOrUpdateGuiPresentation(ConditionHindered.Name, Category.Rules)
            .SetParentCondition(ConditionHindered)
            .AddToDB();

        var conditionTree = ConditionDefinitionBuilder
            .Create($"ConditionTree{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionRangerHideInPlainSight)
            .SetPossessive()
            .CopyParticleReferences(PowerRangerSwiftBladeBattleFocus)
            .AddToDB();

        conditionTree.AddCustomSubFeatures(new CustomBehaviorTree(conditionTree));

        var spellTree = SpellDefinitionBuilder
            .Create($"Tree{NAME}")
            .SetGuiPresentation(Category.Spell)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Defense)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Sphere, 6)
                    .SetSavingThrowData(false, AttributeDefinitions.Strength, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .ExcludeCaster()
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .SetConditionForm(conditionHindered, ConditionForm.ConditionOperation.Add)
                            .Build(),
                        EffectFormBuilder.ConditionForm(
                            conditionTree,
                            ConditionForm.ConditionOperation.Add, true, true),
                        EffectFormBuilder
                            .Create()
                            .SetTempHpForm(10, DieType.D1, 0, true)
                            .Build())
                    .SetParticleEffectParameters(AnimalShapes)
                    .Build())
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.ForestGuardian, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Defense)
            .SetRequiresConcentration(true)
            .SetSubSpells(spellBeast, spellTree)
            .SetEffectDescription(
                // UI Only
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        return spell;
    }

    private sealed class ModifyAttackActionModifierBeast(ConditionDefinition conditionBeast)
        : IModifyAttackActionModifier
    {
        private readonly TrendInfo _trendInfo =
            new(1, FeatureSourceType.Condition, conditionBeast.Name, conditionBeast);

        public void OnAttackComputeModifier(
            RulesetCharacter myself,
            RulesetCharacter defender,
            BattleDefinitions.AttackProximity attackProximity,
            RulesetAttackMode attackMode,
            string effectName,
            ref ActionModifier attackModifier)
        {
            if (attackMode?.AbilityScore == AttributeDefinitions.Strength)
            {
                attackModifier.AttackAdvantageTrends.Add(_trendInfo);
            }
        }
    }

    private sealed class CustomBehaviorTree(ConditionDefinition conditionTree)
        : IModifyAttackActionModifier, IRollSavingThrowInitiated
    {
        private readonly TrendInfo _trendInfo =
            new(1, FeatureSourceType.Condition, conditionTree.Name, conditionTree);

        public void OnAttackComputeModifier(RulesetCharacter myself,
            RulesetCharacter defender,
            BattleDefinitions.AttackProximity attackProximity,
            RulesetAttackMode attackMode,
            string effectName,
            ref ActionModifier attackModifier)
        {
            var abilityScore = attackMode?.abilityScore;

            if (abilityScore == AttributeDefinitions.Dexterity
                || abilityScore == AttributeDefinitions.Wisdom
                || attackProximity == BattleDefinitions.AttackProximity.MagicRange
                || attackProximity == BattleDefinitions.AttackProximity.MagicReach)
            {
                attackModifier.AttackAdvantageTrends.Add(_trendInfo);
            }
        }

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
            if (abilityScoreName == AttributeDefinitions.Constitution)
            {
                advantageTrends.Add(
                    new TrendInfo(1, FeatureSourceType.Condition, conditionTree.Name, conditionTree));
            }
        }
    }

    #endregion

    #region Irresistible Performance

    internal static SpellDefinition BuildIrresistiblePerformance()
    {
        const string NAME = "IrresistiblePerformance";

        var actionAffinityIrresistiblePerformance = FeatureDefinitionActionAffinityBuilder
            .Create($"ActionAffinity{NAME}")
            .SetGuiPresentationNoContent(true)
            .SetForbiddenActions(
                Id.AttackFree, Id.AttackMain, Id.AttackOff, Id.AttackOpportunity, Id.AttackReadied,
                Id.CastBonus, Id.CastInvocation, Id.CastMain, Id.CastReaction, Id.CastReadied, Id.CastRitual,
                Id.CastNoCost)
            .AddToDB();

        var conditionIrresistiblePerformance = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionCharmed, $"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionCharmed)
            .SetParentCondition(ConditionDefinitions.ConditionCharmed)
            .SetPossessive()
            .SetFeatures(actionAffinityIrresistiblePerformance)
            .AddToDB();

        var conditionAffinityIrresistiblePerformanceImmunity = FeatureDefinitionConditionAffinityBuilder
            .Create($"ConditionAffinity{NAME}Immunity")
            .SetGuiPresentationNoContent(true)
            .SetConditionAffinityType(ConditionAffinityType.Immunity)
            .SetConditionType(conditionIrresistiblePerformance)
            .AddToDB();

        foreach (var conditionDefinition in DatabaseRepository.GetDatabase<ConditionDefinition>()
                     .Where(x => x.Features.Any(f =>
                         f is FeatureDefinitionConditionAffinity
                         {
                             ConditionAffinityType: ConditionAffinityType.Immunity
                         } conditionAffinity
                         && conditionAffinity.conditionType == ConditionDefinitions.ConditionCharmed.Name)))

        {
            conditionDefinition.Features.Add(conditionAffinityIrresistiblePerformanceImmunity);
        }

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.IrresistiblePerformance, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEnchantment)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.Cube, 6)
                    .SetSavingThrowData(false, AttributeDefinitions.Charisma, true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(
                            ConditionDefinitionBuilder
                                .Create($"Condition{NAME}ForceFailOnCharmed")
                                .SetGuiPresentationNoContent(true)
                                .SetSilent(Silent.WhenAddedOrRemoved)
                                .AddCustomSubFeatures(new RollSavingThrowFinishedIrresistiblePerformance())
                                .AddToDB()),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionIrresistiblePerformance, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(ConjureFey)
                    .SetEffectEffectParameters(PowerBardTraditionManacalonsPerfection)
                    .Build())
            .AddToDB();

        return spell;
    }

    private sealed class RollSavingThrowFinishedIrresistiblePerformance : IRollSavingThrowFinished
    {
        public void OnSavingThrowFinished(
            RulesetActor rulesetActorCaster,
            RulesetActor rulesetActorDefender,
            int saveBonus,
            string abilityScoreName,
            BaseDefinition sourceDefinition,
            List<TrendInfo> modifierTrends,
            List<TrendInfo> advantageTrends,
            int rollModifier,
            int saveDC,
            bool hasHitVisual,
            ref RollOutcome outcome,
            ref int outcomeDelta,
            List<EffectForm> effectForms)
        {
            if (outcome == RollOutcome.Failure)
            {
                return;
            }

            if (!rulesetActorDefender.ConditionsByCategory
                    .SelectMany(x => x.Value)
                    .Any(x =>
                        x.ConditionDefinition.IsSubtypeOf(ConditionDefinitions.ConditionCharmed.Name) &&
                        x.SourceGuid == rulesetActorCaster?.Guid))
            {
                return;
            }

            outcome = RollOutcome.Failure;
            outcomeDelta = -1;
        }
    }

    #endregion

    #region Backlash

    private const string BacklashName = "Backlash";

    internal static SpellDefinition BuildBacklash()
    {
        // the force damage scales with the slot level used, so there is one power per slot level
        var powersBacklash = new Dictionary<int, FeatureDefinitionPower>();

        for (var slotLevel = 4; slotLevel <= 9; slotLevel++)
        {
            powersBacklash.Add(slotLevel, FeatureDefinitionPowerBuilder
                .Create($"Power{BacklashName}{slotLevel}")
                .SetGuiPresentation(BacklashName, Category.Spell, hidden: true)
                .SetUsesFixed(ActivationTime.NoCost)
                .SetShowCasting(false)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.IndividualsUnique)
                        .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                            EffectDifficultyClassComputation.SpellCastingFeature)
                        .SetEffectForms(
                            EffectFormBuilder
                                .Create()
                                .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                                .SetDamageForm(DamageTypeForce, slotLevel, DieType.D6)
                                .Build())
                        .SetParticleEffectParameters(MagicMissile)
                        .Build())
                .AddToDB());
        }

        // tag driven reduction, so the trigger condition is left at a value the before damage handler ignores
        var reduceDamageBacklash = FeatureDefinitionReduceDamageBuilder
            .Create($"ReduceDamage{BacklashName}")
            .SetGuiPresentation(BacklashName, Category.Spell)
            .AddToDB();

        var conditionBacklash = ConditionDefinitionBuilder
            .Create($"Condition{BacklashName}")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(reduceDamageBacklash)
            .AddToDB();

        conditionBacklash.AddCustomSubFeatures(
            new CustomBehaviorConditionBacklash(conditionBacklash, reduceDamageBacklash, powersBacklash));

        var spell = SpellDefinitionBuilder
            .Create(BacklashName)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(BacklashName, Resources.Backlash, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Reaction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Defense)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetParticleEffectParameters(Shield)
                    .Build())
            .AddToDB();

        spell.AddCustomSubFeatures(new CustomBehaviorBacklash(spell, conditionBacklash, reduceDamageBacklash));

        return spell;
    }

    private static string BacklashTagPrefix(
        BaseDefinition reduceDamageBacklash, GameLocationCharacter defender)
    {
        // same tag format FeatureDefinitionReduceDamage.DamageReduction consumes
        return $"{reduceDamageBacklash.Name}:{defender.Guid}:";
    }

    private sealed class CustomBehaviorBacklash(
        SpellDefinition spellBacklash,
        ConditionDefinition conditionBacklash,
        FeatureDefinitionReduceDamage reduceDamageBacklash)
        : IPhysicalAttackBeforeHitConfirmedOnMe, IMagicEffectBeforeHitConfirmedOnMe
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
            yield return HandleReaction(battleManager, attacker, defender, actualEffectForms, null, rulesetEffect);
        }

        public IEnumerator OnPhysicalAttackBeforeHitConfirmedOnMe(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier actionModifier,
            RulesetAttackMode attackMode,
            bool rangedAttack,
            AdvantageType advantageType,
            List<EffectForm> actualEffectForms,
            bool firstTarget,
            bool criticalHit)
        {
            yield return HandleReaction(battleManager, attacker, defender, actualEffectForms, attackMode, null);
        }

        private IEnumerator HandleReaction(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            List<EffectForm> actualEffectForms,
            RulesetAttackMode attackMode,
            RulesetEffect rulesetEffect)
        {
            var rulesetDefender = defender.RulesetCharacter;

            // the retaliation and clean up run when the attack finishes, which only happens in battle
            // damage reduction tags only apply to the player side
            if (Gui.Battle == null ||
                defender.Side != Side.Ally ||
                attackMode == null && rulesetEffect == null ||
                !defender.CanReact() ||
                !actualEffectForms.Any(x => x.FormType == EffectForm.EffectFormType.Damage) ||
                !rulesetDefender.AreSpellComponentsValid(spellBacklash) ||
                rulesetDefender.HasConditionOfCategoryAndType(AttributeDefinitions.TagEffect, conditionBacklash.Name))
            {
                yield break;
            }

            yield return defender.MyReactToCastSpell(
                spellBacklash, defender, attacker, ReactionValidated, battleManager);

            yield break;

            void ReactionValidated(CharacterActionParams actionParams)
            {
                var slotLevel = actionParams.IntParameter;
                var repertoire = actionParams.SpellRepertoire;
                var abilityModifier = repertoire == null
                    ? 0
                    : AttributeDefinitions.ComputeAbilityScoreModifier(
                        rulesetDefender.TryGetAttributeValue(repertoire.SpellCastingFeature.SpellcastingAbility));
                var reducedDamage = Math.Max(0,
                    rulesetDefender.RollDiceAndSum(DieType.D6, RollContext.None, slotLevel, [], false) +
                    abilityModifier);
                var saveDC = repertoire?.SaveDC ?? 10;

                // the condition holds the reduce damage feature while this attack resolves
                // effect level stores the slot level and amount stores the spell save DC
                rulesetDefender.InflictCondition(
                    conditionBacklash.Name,
                    DurationType.Round,
                    0,
                    TurnOccurenceType.StartOfTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetDefender.guid,
                    rulesetDefender.CurrentFaction.Name,
                    slotLevel,
                    conditionBacklash.Name,
                    saveDC,
                    0,
                    0);

                var tag = BacklashTagPrefix(reduceDamageBacklash, defender) + reducedDamage;

                attackMode?.AddAttackTagAsNeeded(tag);
                rulesetEffect?.SourceTags.Add(tag);

                rulesetDefender.DamageReduced(rulesetDefender, reduceDamageBacklash, reducedDamage);
            }
        }
    }

    private sealed class CustomBehaviorConditionBacklash(
        ConditionDefinition conditionBacklash,
        FeatureDefinitionReduceDamage reduceDamageBacklash,
        Dictionary<int, FeatureDefinitionPower> powersBacklash)
        : IPhysicalAttackFinishedOnMe, IMagicEffectFinishedOnMe
    {
        public IEnumerator OnMagicEffectFinishedOnMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            List<GameLocationCharacter> targets)
        {
            var rulesetEffect = action.ActionParams.RulesetEffect;

            // casting Backlash itself finishes on the caster, which isn't the attack that triggered it
            if (rulesetEffect?.SourceDefinition is SpellDefinition { Name: BacklashName })
            {
                yield break;
            }

            HandleRetaliation(attacker, defender, rulesetEffect?.SourceTags);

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
            HandleRetaliation(attacker, defender, attackMode?.AttackTags);

            yield break;
        }

        private void HandleRetaliation(
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            List<string> sourceTags)
        {
            var rulesetDefender = defender.RulesetCharacter;

            if (!rulesetDefender.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionBacklash.Name, out var activeCondition))
            {
                return;
            }

            var slotLevel = activeCondition.EffectLevel;
            var saveDC = activeCondition.Amount;

            rulesetDefender.RemoveCondition(activeCondition);

            // drop any reduction this attack didn't use up
            var prefix = BacklashTagPrefix(reduceDamageBacklash, defender);

            sourceTags?.RemoveAll(x => x.StartsWith(prefix));

            // damage from a spell effect object like Spiritual Weapon comes from the creature controlling it
            attacker = attacker.GetEffectControllerOrSelf();

            // the spell lets you choose to force the save, so it's skipped against allies and applied to anyone else
            if (attacker == defender ||
                attacker.Side == defender.Side ||
                attacker.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                !defender.IsWithinRange(attacker, 12) ||
                !powersBacklash.TryGetValue(Math.Min(9, Math.Max(4, slotLevel)), out var powerBacklash))
            {
                return;
            }

            var usablePower = PowerProvider.Get(powerBacklash, rulesetDefender);

            // use the save DC of the repertoire that cast the spell
            usablePower.saveDC = saveDC;
            defender.MyExecuteActionSpendPower(usablePower, attacker);
        }
    }

    #endregion

    #region Summon Elemental

    private const string SummonElementalName = "SummonElemental";

    internal static SpellDefinition BuildSummonElemental()
    {
        const string NAME = SummonElementalName;

        var conditionAttackRoll = BuildSummonSpiritConditionAttackRoll(NAME);

        var commonFeatures = new[]
        {
            BuildSummonSpiritInitiative(NAME), FeatureDefinitionMoveModes.MoveModeMove8,
            FeatureDefinitionSenses.SenseNormalVision, FeatureDefinitionSenses.SenseDarkvision12,
            DamageAffinityPoisonImmunity, ConditionAffinityExhaustionImmunity,
            GetSummonSpiritConditionImmunity(ConditionDefinitions.ConditionParalyzed),
            GetSummonSpiritConditionImmunity(ConditionDefinitions.ConditionPetrified), ConditionAffinityPoisonImmunity
        };

        var damageAffinityPiercingResistance = FeatureDefinitionDamageAffinityBuilder
            .Create($"DamageAffinity{NAME}PiercingResistance")
            .SetGuiPresentation(Category.Feature)
            .SetDamageAffinityType(DamageAffinityType.Resistance)
            .SetDamageType(DamageTypePiercing)
            .AddToDB();

        var damageAffinitySlashingResistance = FeatureDefinitionDamageAffinityBuilder
            .Create($"DamageAffinity{NAME}SlashingResistance")
            .SetGuiPresentation(Category.Feature)
            .SetDamageAffinityType(DamageAffinityType.Resistance)
            .SetDamageType(DamageTypeSlashing)
            .AddToDB();

        // Solasta has no burrow or swim speeds and no water elemental, so the Water spirit uses the Ice Elemental
        var elements = new (string Form, MonsterDefinition Monster, string AttackName, string DamageType,
            FeatureDefinition[] Features, BaseDefinition Sprite)[]
            {
                ("Air", MonsterDefinitions.Air_Elemental, "Attack_Air_Elemental_Slam", DamageTypeLightning,
                    [
                        FeatureDefinitionMoveModes.MoveModeFly8, DamageAffinityLightningResistance,
                        DamageAffinityThunderResistance
                    ], ConjureElementalAir),
                ("Earth", MonsterDefinitions.Earth_Elemental, "Attack_Earth_Elemental_Slam", DamageTypeBludgeoning,
                    [damageAffinityPiercingResistance, damageAffinitySlashingResistance], ConjureElemental),
                ("Fire", MonsterDefinitions.Fire_Elemental, "Attack_Fire_Elemental_Touch", DamageTypeFire,
                    [DamageAffinityFireImmunity], ConjureElementalFire),
                ("Water", MonsterDefinitions.Ice_Elemental, "Attack_Ice_Elemental_Slam", DamageTypeCold,
                    [DamageAffinityAcidResistance], ConjureMinorElementals)
            };

        var subSpells = new List<SpellDefinition>();

        // RAW the spell's level sets the spirit's stats, so build one spirit per element and slot level
        for (var level = 4; level <= 9; level++)
        {
            foreach (var (form, monster, attackName, damageType, features, sprite) in elements)
            {
                var attack = BuildSummonSpiritAttack(
                    GetSummonSpiritBaseAttack(monster, attackName), $"Attack{NAME}{form}{level}", $"Attack{NAME}Slam",
                    EffectFormBuilder.DamageForm(damageType, 1, DieType.D10, 4 + level));

                var spirit = MonsterDefinitionBuilder
                    .Create(monster, $"{NAME}{form}Spirit{level}")
                    .SetOrUpdateGuiPresentation($"{NAME}{form}Spirit", Category.Monster)
                    .SetFeatures([.. commonFeatures, .. features])
                    .SetAttackIterations(new MonsterAttackIteration(attack, level / 2))
                    .SetArmorClass(11 + level)
                    .SetAbilityScores(18, 15, 17, 4, 10, 16)
                    .SetSavingThrowScores()
                    .SetSkillScores()
                    .SetStandardHitPoints(50 + (10 * (level - 4)))
                    .SetSizeDefinition(CharacterSizeDefinitions.Medium)
                    .SetAlignment(MonsterDefinitionBuilder.NeutralAlignment)
                    .SetCharacterFamily(CharacterFamilyDefinitions.Elemental.Name)
                    .SetCreatureTags(NAME)
                    .SetChallengeRating(0)
                    .NoExperienceGain()
                    .SetDroppedLootDefinition(null)
                    .SetFullyControlledWhenAllied(true)
                    .SetDefaultFaction(FactionDefinitions.Party)
                    .SetBestiaryEntry(BestiaryDefinitions.BestiaryEntry.None)
                    .SetDungeonMakerPresence(MonsterDefinition.DungeonMaker.None)
                    .AddToDB();

                // the base elementals are Large and the spirit is Medium
                spirit.MonsterPresentation.maleModelScale *= 0.7f;
                spirit.MonsterPresentation.femaleModelScale *= 0.7f;

                var subSpell = SpellDefinitionBuilder
                    .Create($"{NAME}{form}{level}")
                    .SetGuiPresentation($"{NAME}{form}", Category.Spell, sprite)
                    .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
                    .SetSpellLevel(4)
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
                            .SetParticleEffectParameters(ConjureElemental)
                            .Build())
                    .AddCustomSubFeatures(new PowerOrSpellFinishedByMeSummonSpirit(conditionAttackRoll))
                    .AddToDB();

                UpcastConjureElementalAndFey.RegisterSlotLevelSubspell(subSpell, level);

                subSpells.Add(subSpell);
            }
        }

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.SummonElemental, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            // RAW requires a gold-inlaid vial worth 400+ GP; no buyable item matches, so a pouch or focus is enough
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

        return spell;
    }

    #endregion

    #region Festering Blast

    internal static SpellDefinition BuildFesteringBlast()
    {
        const string NAME = "FesteringBlast";

        var conditionFesteringBlast = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionPoisoned, $"Condition{NAME}")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .SetParentCondition(ConditionDefinitions.ConditionPoisoned)
            // applied at the start of each of the target's turns, as the spell's duration ends at start of turn
            .SetRecurrentEffectForms(
                EffectFormBuilder
                    .Create()
                    .SetDamageForm(DamageTypePoison, 2, DieType.D10)
                    .Build())
            .AddToDB();

        conditionFesteringBlast.specialDuration = false;

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.FesteringBlast, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolNecromancy)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1, TurnOccurenceType.StartOfTurn)
                    // RAW the line is 10 feet wide; Solasta lines are always 5 feet wide
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Line, 12)
                    .ExcludeCaster()
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetDamageForm(DamageTypeNecrotic, 4, DieType.D10)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .SetConditionForm(conditionFesteringBlast, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(PowerDragonbornBreathWeaponBlack)
                    .SetImpactEffectParameters(PoisonSpray)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Life Inversion Field

    private static ConditionDefinition _conditionLifeInversionField;
    private static ConditionDefinition _conditionLifeInversionFieldSaved;

    internal static SpellDefinition BuildLifeInversionField()
    {
        const string NAME = "LifeInversionField";

        // marks a creature that already got hit by the field this turn
        _conditionLifeInversionFieldSaved = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Saved")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        var behavior = new CustomBehaviorLifeInversionField();

        _conditionLifeInversionField = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionBlessed)
            .SetPossessive()
            .SetSilent(Silent.WhenAddedOrRemoved)
            .CopyParticleReferences(ConditionDefinitions.ConditionSpiritGuardiansSelf)
            .AddCustomSubFeatures(behavior)
            .AddToDB();

        // tints the emanation purple so it stands apart from Spirit Guardians
        const float LifeInversionFieldHue = 0.78f;
        const float LifeInversionFieldMinSaturation = 0.6f;
        var conditionField = _conditionLifeInversionField;

        RecoloredParticles.Recolor(conditionField.conditionStartParticleReference, $"{NAME}StartParticle",
            LifeInversionFieldHue, LifeInversionFieldMinSaturation,
            reference => conditionField.conditionStartParticleReference = reference);
        RecoloredParticles.Recolor(conditionField.conditionParticleReference, $"{NAME}Particle",
            LifeInversionFieldHue, LifeInversionFieldMinSaturation,
            reference => conditionField.conditionParticleReference = reference);
        RecoloredParticles.Recolor(conditionField.conditionEndParticleReference, $"{NAME}EndParticle",
            LifeInversionFieldHue, LifeInversionFieldMinSaturation,
            reference => conditionField.conditionEndParticleReference = reference);

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.LifeInversionField, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(_conditionLifeInversionField))
                    .SetParticleEffectParameters(FalseLife)
                    .Build())
            .AddCustomSubFeatures(behavior)
            .AddToDB();

        return spell;
    }

    private sealed class CustomBehaviorLifeInversionField
        : IPowerOrSpellFinishedByMe, IOnConditionAddedOrRemoved, ICharacterTurnStartListener
    {
        private const int AuraRange = 6; // 30 feet

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action is not CharacterActionCastSpell actionCastSpell)
            {
                yield break;
            }

            var rulesetCaster = action.ActingCharacter.RulesetCharacter;

            if (!rulesetCaster.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, _conditionLifeInversionField.Name, out var activeCondition))
            {
                yield break;
            }

            // keep the spell save DC on the condition so the handler can use it later
            rulesetCaster.EnumerateFeaturesToBrowse<ISpellCastingAffinityProvider>(
                rulesetCaster.FeaturesToBrowse, rulesetCaster.FeaturesOrigin);
            activeCondition.Amount = rulesetCaster.ComputeSaveDC(actionCastSpell.activeSpell.SpellRepertoire);

            // 4d8 + 1d8 per slot level above 4th; the field is already up so this heal triggers it
            var diceNumber = actionCastSpell.activeSpell.EffectLevel;
            var healing = rulesetCaster.RollDiceAndSum(
                DieType.D8, RollContext.HealValueRoll, diceNumber, [],
                maximumDamage: rulesetCaster.ReceivesMaximizedHealing());

            rulesetCaster.ReceiveHealing(healing, true, rulesetCaster.Guid);
        }

        // required to ensure the behavior will still work after loading a save
        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            rulesetCharacter.HealingReceived -= HealingReceivedHandler;
            rulesetCharacter.HealingReceived += HealingReceivedHandler;
        }

        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            target.HealingReceived -= HealingReceivedHandler;
            target.HealingReceived += HealingReceivedHandler;
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            target.HealingReceived -= HealingReceivedHandler;
        }

        private static void HealingReceivedHandler(
            RulesetCharacter character,
            int healing,
            ulong sourceGuid,
            HealingCap healingCaps,
            IHealingModificationProvider healingModificationProvider)
        {
            if (healing <= 0)
            {
                return;
            }

            if (!character.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, _conditionLifeInversionField.Name, out var activeCondition))
            {
                character.HealingReceived -= HealingReceivedHandler;

                return;
            }

            var caster = GameLocationCharacter.GetFromActor(character);

            if (caster == null)
            {
                return;
            }

            var locationCharacterService = ServiceRepository.GetService<IGameLocationCharacterService>();
            var contenders =
                Gui.Battle?.AllContenders ??
                locationCharacterService.PartyCharacters.Union(locationCharacterService.GuestCharacters);

            // the player cannot be asked to pick a creature here, so the closest valid creature is chosen
            var target = contenders
                .Where(x =>
                    x != caster &&
                    x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                    caster.IsOppositeSide(x.Side) &&
                    caster.IsWithinRange(x, AuraRange) &&
                    caster.CanPerceiveTarget(x) &&
                    !x.RulesetCharacter.HasConditionOfCategoryAndType(
                        AttributeDefinitions.TagEffect, _conditionLifeInversionFieldSaved.Name))
                .OrderBy(x => DistanceCalculation.GetDistanceFromCharacters(caster, x))
                .FirstOrDefault();

            if (target == null)
            {
                return;
            }

            var rulesetTarget = target.RulesetCharacter;

            // a creature makes this save only once per turn
            rulesetTarget.InflictCondition(
                _conditionLifeInversionFieldSaved.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfSourceTurn,
                AttributeDefinitions.TagEffect,
                character.Guid,
                character.CurrentFaction.Name,
                1,
                _conditionLifeInversionFieldSaved.Name,
                0,
                0,
                0);

            EffectHelpers.StartVisualEffect(caster, target, VampiricTouch);

            var modifierTrend = rulesetTarget.actionModifier.savingThrowModifierTrends;
            var advantageTrends = rulesetTarget.actionModifier.savingThrowAdvantageTrends;
            var conModifier = AttributeDefinitions.ComputeAbilityScoreModifier(
                rulesetTarget.TryGetAttributeValue(AttributeDefinitions.Constitution));

            rulesetTarget.RollSavingThrow(0, AttributeDefinitions.Constitution, null, modifierTrend,
                advantageTrends, conModifier, activeCondition.Amount, true, out var savingOutcome, out _);

            if (savingOutcome is RollOutcome.Success or RollOutcome.CriticalSuccess)
            {
                return;
            }

            // half the hit points regained, rounded up
            var damage = (healing + 1) / 2;
            var currentHitPoints = rulesetTarget.CurrentHitPoints;

            rulesetTarget.SustainDamage(damage, DamageTypeNecrotic, false, character.Guid, null, out _);
            rulesetTarget.DamageSustained?.Invoke(
                rulesetTarget, damage, DamageTypeNecrotic, true, currentHitPoints > damage, false);
        }
    }

    #endregion

    #region Charm Monster

    internal static SpellDefinition BuildCharmMonster()
    {
        const string NAME = "CharmMonster";

        // the Charmed condition ends when the caster or one of the caster's allies damages the target
        var featureCharmMonster = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new DamagedOnMeCharmMonster($"Condition{NAME}"))
            .AddToDB();

        var conditionCharmMonster = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionCharmed, $"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionCharmed)
            .SetParentCondition(ConditionDefinitions.ConditionCharmed)
            .SetPossessive()
            .SetConditionType(ConditionType.Detrimental)
            .AddFeatures(featureCharmMonster)
            .AddToDB();

        // short lived marker that gives the target advantage on the save when it is already in a fight
        var conditionAdvantage = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Advantage")
            .SetGuiPresentation($"Condition{NAME}", Category.Condition)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(
                FeatureDefinitionBuilder
                    .Create($"Feature{NAME}Advantage")
                    .SetGuiPresentationNoContent(true)
                    .AddCustomSubFeatures(new RollSavingThrowInitiatedCharmMonster())
                    .AddToDB())
            .AddToDB();

        conditionAdvantage.GuiPresentation.hidden = true;

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.CharmMonster, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEnchantment)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(false)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    // 30 feet
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel,
                        additionalTargetsPerIncrement: 1)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionCharmMonster, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(CharmPerson)
                    .Build())
            .AddToDB();

        spell.AddCustomSubFeatures(new MagicEffectBeforeHitConfirmedOnEnemyCharmMonster(spell, conditionAdvantage));

        return spell;
    }

    private sealed class DamagedOnMeCharmMonster(string conditionName)
        : IPhysicalAttackFinishedOnMe, IMagicEffectFinishedOnMe
    {
        public IEnumerator OnPhysicalAttackFinishedOnMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            if (damageAmount > 0)
            {
                BreakCharm(attacker, defender);
            }

            yield break;
        }

        public IEnumerator OnMagicEffectFinishedOnMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            List<GameLocationCharacter> targets)
        {
            var effectForms = (action as CharacterActionMagicEffect)?.ActionParams?.activeEffect?.EffectDescription
                ?.EffectForms;

            if (effectForms != null && effectForms.Any(x => x.FormType == EffectForm.EffectFormType.Damage))
            {
                BreakCharm(attacker, defender);
            }

            yield break;
        }

        private void BreakCharm(GameLocationCharacter attacker, GameLocationCharacter defender)
        {
            var rulesetDefender = defender.RulesetCharacter;

            if (attacker == null ||
                rulesetDefender == null ||
                !rulesetDefender.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionName, out var activeCondition) ||
                !RulesetEntity.TryGetEntity<RulesetCharacter>(activeCondition.SourceGuid, out var rulesetCaster))
            {
                return;
            }

            // damage from a spell effect object like Spiritual Weapon comes from the creature controlling it
            attacker = attacker.GetEffectControllerOrSelf();

            var caster = GameLocationCharacter.GetFromActor(rulesetCaster);

            // the caster and everyone on the caster's side count as "you or your allies"
            if (caster == null || attacker == defender || attacker.Side != caster.Side)
            {
                return;
            }

            rulesetDefender.RemoveCondition(activeCondition);
        }
    }

    private sealed class MagicEffectBeforeHitConfirmedOnEnemyCharmMonster(
        SpellDefinition spell,
        ConditionDefinition conditionAdvantage) : IMagicEffectBeforeHitConfirmedOnEnemy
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
            if (rulesetEffect is not RulesetEffectSpell rulesetEffectSpell ||
                rulesetEffectSpell.SpellDefinition != spell ||
                Gui.Battle == null)
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;
            var rulesetDefender = defender.RulesetActor;

            rulesetDefender.InflictCondition(
                conditionAdvantage.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                conditionAdvantage.Name,
                0,
                0,
                0);
        }
    }

    private sealed class RollSavingThrowInitiatedCharmMonster : IRollSavingThrowInitiated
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
            if (sourceDefinition is not SpellDefinition { Name: "CharmMonster" } spell)
            {
                return;
            }

            advantageTrends.Add(new TrendInfo(1, FeatureSourceType.Spell, spell.Name, spell));
        }
    }

    #endregion

    #region Compulsion

    internal static SpellDefinition BuildCompulsion()
    {
        const string NAME = "Compulsion";

        // Solasta has no way to let the caster pick a horizontal direction with a Bonus Action, so the charmed
        // creatures are compelled to use as much movement as possible to move away from the caster each turn.
        var conditionCompulsion = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionCharmed, $"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionCharmed)
            .SetParentCondition(ConditionDefinitions.ConditionCharmed)
            .SetPossessive()
            .SetConditionType(ConditionType.Detrimental)
            .SetBrain(DecisionPackageDefinitions.Fear, forceBehavior: true, fearSource: true)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.Compulsion, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEnchantment)
            .SetSpellLevel(4)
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
                    // 30 feet
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique, 6)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionCompulsion, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .Build())
                    .SetParticleEffectParameters(Command)
                    .Build())
            .AddToDB();

        return spell;
    }

    #endregion

    #region Grasping Vine

    private const string GraspingVineName = "GraspingVine";
    private const string GraspingVineProxyName = $"Proxy{GraspingVineName}";
    private const string GraspingVineGrappledName = $"Condition{GraspingVineName}Grappled";
    private const int GraspingVineRangeInCells = 6; // 30 feet around the vine

    internal static SpellDefinition BuildGraspingVine()
    {
        const string NAME = GraspingVineName;

        var sprite = Sprites.GetSprite(NAME, Resources.GraspingVine, 128);

        var battlePackage = AiHelpers.BuildDecisionPackageBreakFree(GraspingVineGrappledName);

        // grappled: speed 0, escape with a Strength check against the caster's spell save DC
        var conditionGrappled = ConditionDefinitionBuilder
            .Create(GraspingVineGrappledName)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionGrappled)
            .SetConditionType(ConditionType.Detrimental)
            .SetParentCondition(ConditionDefinitions.ConditionGrappled)
            .SetFixedAmount((int)AiHelpers.BreakFreeType.DoStrengthCheckAgainstCasterDC)
            .SetBrain(battlePackage, true)
            .SetFeatures(
                FeatureDefinitionActionAffinitys.ActionAffinityGrappled,
                FeatureDefinitionMovementAffinitys.MovementAffinityConditionRestrained)
            .AddToDB();

        var proxyGraspingVine = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxyEntangle, GraspingVineProxyName)
            .SetOrUpdateGuiPresentation(NAME, Category.Spell)
            .AddToDB();

        var filter = new FilterTargetingCharacterGraspingVine();

        var powerLash = BuildGraspingVineLash($"Power{NAME}Lash", ActivationTime.BonusAction, sprite, filter);
        var powerLashOnCast = BuildGraspingVineLash($"Power{NAME}LashOnCast", ActivationTime.NoCost, sprite, filter);

        var powerRelease = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Release")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .ExcludeCaster()
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(conditionGrappled, ConditionForm.ConditionOperation.Remove))
                    .Build())
            .AddToDB();

        powerRelease.AddCustomSubFeatures(new FilterTargetingCharacterGraspingVineRelease(conditionGrappled));

        var conditionGraspingVine = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionGuided)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(powerLash, powerRelease)
            .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
            .AddToDB();

        conditionGraspingVine.AddCustomSubFeatures(new ConditionRemovedGraspingVine(conditionGrappled));

        // the cast itself includes the first lash, so grant it for the rest of the turn
        var conditionGraspingVineOnCast = ConditionDefinitionBuilder
            .Create($"Condition{NAME}OnCast")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionGuided)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialDuration(DurationType.Round, 1)
            .SetFeatures(powerLashOnCast)
            .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
            .AddToDB();

        var behavior = new PowerOrSpellFinishedByMeGraspingVine(conditionGraspingVine, conditionGrappled);

        powerLash.AddCustomSubFeatures(behavior);
        powerLashOnCast.AddCustomSubFeatures(behavior);

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.Position)
                    // one more creature can be grappled for each slot level above 4th
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalTargetsPerIncrement: 1)
                    .SetEffectForms(
                        EffectFormBuilder.Create().SetSummonEffectProxyForm(proxyGraspingVine).Build(),
                        EffectFormBuilder.ConditionForm(
                            conditionGraspingVine, ConditionForm.ConditionOperation.Add, true, true),
                        EffectFormBuilder.ConditionForm(
                            conditionGraspingVineOnCast, ConditionForm.ConditionOperation.Add, true, true))
                    .SetParticleEffectParameters(Entangle)
                    .Build())
            .AddToDB();

        return spell;
    }

    private static FeatureDefinitionPower BuildGraspingVineLash(
        string name, ActivationTime activationTime, AssetReferenceSprite sprite, FilterTargetingCharacterGraspingVine filter)
    {
        var power = FeatureDefinitionPowerBuilder
            .Create(name)
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(activationTime, activationTime == ActivationTime.NoCost ? RechargeRate.LongRest : RechargeRate.AtWill)
            .SetShowCasting(false)
            .SetUseSpellAttack()
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    // the target must be within 30 feet of the vine, which is checked by the filter
                    .SetTargetingData(Side.All, RangeType.RangeHit, 24, TargetType.IndividualsUnique)
                    .ExcludeCaster()
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeBludgeoning, 4, DieType.D8))
                    .SetParticleEffectParameters(Entangle)
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(filter);

        return power;
    }

    private static GameLocationCharacter GetGraspingVine(RulesetCharacter rulesetCaster)
    {
        var proxy = rulesetCaster.ControlledEffectProxies
            .FirstOrDefault(x => x.EffectProxyDefinition.Name == GraspingVineProxyName);

        return proxy == null ? null : GameLocationCharacter.GetFromActor(proxy);
    }

    private sealed class FilterTargetingCharacterGraspingVine : IFilterTargetingCharacter
    {
        public bool EnforceFullSelection => false;

        public bool IsValid(CursorLocationSelectTarget __instance, GameLocationCharacter target)
        {
            var vine = GetGraspingVine(__instance.ActionParams.ActingCharacter.RulesetCharacter);

            var isValid = vine != null &&
                          DistanceCalculation.GetDistanceFromCharacters(vine, target) <= GraspingVineRangeInCells;

            if (!isValid)
            {
                __instance.actionModifier.FailureFlags.Add("Failure/&MustBeWithinGraspingVineRange");
            }

            return isValid;
        }
    }

    private sealed class FilterTargetingCharacterGraspingVineRelease(ConditionDefinition conditionGrappled)
        : IFilterTargetingCharacter
    {
        public bool EnforceFullSelection => false;

        public bool IsValid(CursorLocationSelectTarget __instance, GameLocationCharacter target)
        {
            var casterGuid = __instance.ActionParams.ActingCharacter.RulesetCharacter.Guid;

            var isValid = target.RulesetCharacter != null &&
                          target.RulesetCharacter.AllConditions.Any(x =>
                              x.ConditionDefinition == conditionGrappled && x.SourceGuid == casterGuid);

            if (!isValid)
            {
                __instance.actionModifier.FailureFlags.Add("Failure/&MustBeGrappledByGraspingVine");
            }

            return isValid;
        }
    }

    // when the spell ends, whoever is still held by the vine is released
    private sealed class ConditionRemovedGraspingVine(ConditionDefinition conditionGrappled)
        : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // empty
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            foreach (var rulesetHeld in ServiceRepository.GetService<IGameLocationCharacterService>()
                         .ValidCharacters
                         .Select(x => x.RulesetCharacter)
                         .Where(x => x != null)
                         .ToArray())
            {
                foreach (var activeCondition in rulesetHeld.AllConditions
                             .Where(x => x.ConditionDefinition == conditionGrappled && x.SourceGuid == target.Guid)
                             .ToArray())
                {
                    rulesetHeld.RemoveCondition(activeCondition);
                }
            }
        }
    }

    private sealed class PowerOrSpellFinishedByMeGraspingVine(
        ConditionDefinition conditionGraspingVine,
        ConditionDefinition conditionGrappled) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var attacker = action.ActingCharacter;
            var rulesetCaster = attacker.RulesetCharacter;

            if (action.Countered ||
                action.ExecutionFailed ||
                action.AttackRollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                !rulesetCaster.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionGraspingVine.Name, out var vineCondition))
            {
                yield break;
            }

            var vine = GetGraspingVine(rulesetCaster);

            if (vine == null)
            {
                yield break;
            }

            // the vine grapples one creature at a time, plus one per slot level above 4th
            var maxGrappled = 1 + System.Math.Max(0, vineCondition.EffectLevel - 4);
            var characterService = ServiceRepository.GetService<IGameLocationCharacterService>();
            var positioningService = ServiceRepository.GetService<IGameLocationPositioningService>();
            var environmentService = ServiceRepository.GetService<IGameLocationEnvironmentService>();
            var actionService = ServiceRepository.GetService<IGameLocationActionService>();

            foreach (var target in action.ActionParams.TargetCharacters)
            {
                var rulesetTarget = target.RulesetCharacter;

                if (rulesetTarget == null || rulesetTarget.IsDeadOrDyingOrUnconscious)
                {
                    continue;
                }

                // pull up to 30 feet toward the vine
                if (rulesetTarget.CanReceiveMotion &&
                    environmentService.ComputePushDestination(
                        vine.LocationPosition, target, GraspingVineRangeInCells, true, positioningService,
                        out var destination, out _))
                {
                    actionService.StopCharacterActions(target, CharacterAction.InterruptionType.ForcedMovement);
                    actionService.ExecuteAction(
                        new CharacterActionParams(target, Id.Pushed, destination)
                        {
                            CanBeCancelled = false, CanBeAborted = false, BoolParameter4 = false
                        }, null, false);
                }

                // Huge or smaller is grappled
                if (rulesetTarget.SizeDefinition == CharacterSizeDefinitions.Gargantuan ||
                    rulesetTarget.AllConditions.Any(x =>
                        x.ConditionDefinition == conditionGrappled && x.SourceGuid == rulesetCaster.Guid))
                {
                    continue;
                }

                var currentlyGrappled = characterService.ValidCharacters.Count(x =>
                    x.RulesetCharacter != null &&
                    x.RulesetCharacter.AllConditions.Any(c =>
                        c.ConditionDefinition == conditionGrappled && c.SourceGuid == rulesetCaster.Guid));

                if (currentlyGrappled >= maxGrappled)
                {
                    continue;
                }

                var rulesetCondition = RulesetCondition.CreateActiveCondition(
                    rulesetTarget.Guid,
                    conditionGrappled,
                    DurationType.Minute,
                    1,
                    TurnOccurenceType.EndOfTurn,
                    rulesetCaster.Guid,
                    rulesetCaster.CurrentFaction.Name);

                rulesetCondition.Amount = (int)AiHelpers.BreakFreeType.DoStrengthCheckAgainstCasterDC;
                rulesetTarget.AddConditionOfCategory(AttributeDefinitions.TagEffect, rulesetCondition);
            }
        }
    }

    #endregion

    #region Otiluke's Resilient Sphere

    internal static SpellDefinition BuildOtilukesResilientSphere()
    {
        const string NAME = "OtilukesResilientSphere";

        // nothing can damage a creature inside the sphere
        var damageAffinities = new[]
            {
                DamageTypeAcid, DamageTypeBludgeoning, DamageTypeCold, DamageTypeFire, DamageTypeForce,
                DamageTypeLightning, DamageTypeNecrotic, DamageTypePiercing, DamageTypePoison, DamageTypePsychic,
                DamageTypeRadiant, DamageTypeSlashing, DamageTypeThunder
            }
            .Select(damageType => FeatureDefinitionDamageAffinityBuilder
                .Create($"DamageAffinity{NAME}{damageType}")
                .SetGuiPresentationNoContent(true)
                .SetDamageType(damageType)
                .SetDamageAffinityType(DamageAffinityType.Immunity)
                .AddToDB())
            .Cast<FeatureDefinition>()
            .ToList();

        // a creature inside the sphere can't damage anything outside it
        var actionAffinity = FeatureDefinitionActionAffinityBuilder
            .Create($"ActionAffinity{NAME}")
            .SetGuiPresentationNoContent(true)
            .SetForbiddenActions(
                Id.AttackFree, Id.AttackMain, Id.AttackOff, Id.AttackOpportunity, Id.AttackReadied,
                Id.CastBonus, Id.CastInvocation, Id.CastMain, Id.CastReaction, Id.CastReadied, Id.CastRitual,
                Id.CastNoCost)
            .AddToDB();

        // rolling the sphere moves the creature at up to half its Speed
        var movementAffinity = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinity{NAME}")
            .SetGuiPresentationNoContent(true)
            .SetBaseSpeedMultiplicativeModifier(0.5f)
            .AddToDB();

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionProtectedFromEnergyCold)
            .SetConditionType(ConditionType.Neutral)
            .SetFeatures([.. damageAffinities, actionAffinity, movementAffinity])
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("OtilukesResilientSphere", Resources.OtilukesResilientSphere, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Defense)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    // a willing creature doesn't roll
                    .SetSavingThrowData(true, AttributeDefinitions.Dexterity, true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(condition, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(WallOfForce)
                    .Build())
            .AddToDB();

        spell.AddCustomSubFeatures(new FilterTargetingCharacterOtilukesResilientSphere());

        // a Disintegrate spell targeting the sphere destroys it without harming anything inside
        Disintegrate.AddCustomSubFeatures(new PowerOrSpellFinishedByMeDisintegrateResilientSphere(condition));

        return spell;
    }

    // Large or smaller creatures only
    private sealed class FilterTargetingCharacterOtilukesResilientSphere : IFilterTargetingCharacter
    {
        public bool EnforceFullSelection => false;

        public bool IsValid(CursorLocationSelectTarget __instance, GameLocationCharacter target)
        {
            var size = target.RulesetCharacter?.SizeDefinition;

            if (size != CharacterSizeDefinitions.Huge && size != CharacterSizeDefinitions.Gargantuan)
            {
                return true;
            }

            __instance.actionModifier.FailureFlags.Add("Failure/&FailureFlagTargetMustBeLargeOrSmaller");

            return false;
        }
    }

    private sealed class PowerOrSpellFinishedByMeDisintegrateResilientSphere(ConditionDefinition condition)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            foreach (var target in action.ActionParams.TargetCharacters)
            {
                var rulesetTarget = target.RulesetCharacter;

                if (rulesetTarget != null &&
                    rulesetTarget.TryGetConditionOfCategoryAndType(
                        AttributeDefinitions.TagEffect, condition.Name, out var activeCondition))
                {
                    rulesetTarget.RemoveCondition(activeCondition);
                }
            }

            yield break;
        }
    }

    #endregion
}
