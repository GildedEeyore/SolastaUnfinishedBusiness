using System;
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
using SolastaUnfinishedBusiness.Properties;
using UnityEngine.AddressableAssets;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.ConditionDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Spells;

// 2024 PHB and Arcana Unleashed spells added in one batch: Hex, Plant Growth, Conjure Barrage, Blink, Bigby's Hand,
// Antilife Shell, Forcecage, Flesh to Stone, Imprisonment, Prismatic Wall, Storm of Vengeance, Tsunami,
// Moment of Prescience, Summon Construct, Summon Aberration and Summon Fiend
internal static partial class SpellBuilders
{
    // the icon of an existing definition, until the generated art for the new spells is registered
    private static AssetReferenceSprite SpriteOf(BaseDefinition definition)
    {
        return definition.GuiPresentation.SpriteReference;
    }

    private static MonsterDefinition Monster(string name)
    {
        return GetDefinition<MonsterDefinition>(name);
    }

    #region Hex

    internal static SpellDefinition BuildHex()
    {
        const string NAME = "Hex";

        var conditionMarked = ConditionDefinitionBuilder
            .Create(ConditionMarkedByHunter, $"Condition{NAME}Marked")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .AddToDB();

        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create(FeatureDefinitionAdditionalDamages.AdditionalDamageHuntersMark, $"AdditionalDamage{NAME}")
            .SetGuiPresentationNoContent(true)
            .SetNotificationTag(NAME)
            .SetSpecificDamageType(DamageTypeNecrotic)
            .SetDamageDice(DieType.D6, 1)
            .AddToDB();

        additionalDamage.requiredTargetCondition = conditionMarked;

        var conditionHex = ConditionDefinitionBuilder
            .Create(GetDefinition<ConditionDefinition>("ConditionHuntersMark"), $"Condition{NAME}")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .SetFeatures(additionalDamage)
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(HuntersMark, NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.Hex, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEnchantment)
            .SetSpellLevel(1)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(HuntersMark.EffectDescription)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(conditionMarked),
                        EffectFormBuilder.ConditionForm(conditionHex, ConditionForm.ConditionOperation.Add, true))
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Plant Growth

    internal static SpellDefinition BuildPlantGrowth()
    {
        const string NAME = "PlantGrowth";

        var proxy = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxyEntangle, $"Proxy{NAME}")
            .SetOrUpdateGuiPresentation(NAME, Category.Spell)
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.PlantGrowth, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(3)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetRequiresConcentration(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(SpikeGrowth.EffectDescription)
                    .SetTargetingData(Side.All, RangeType.Distance, 18, TargetType.Sphere, 4)
                    .SetDurationData(DurationType.Hour, 1)
                    .SetRecurrentEffect(RecurrentEffect.No)
                    .SetEffectForms(
                        EffectFormBuilder.Create().SetSummonEffectProxyForm(proxy).Build(),
                        EffectFormBuilder.TopologyForm(TopologyForm.Type.DifficultThrough, false))
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Conjure Barrage

    internal static SpellDefinition BuildConjureBarrage()
    {
        const string NAME = "ConjureBarrage";

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.ConjureBarrage, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(3)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(false)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(ConeOfCold.EffectDescription)
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypePiercing, 5, DieType.D8)
                            .Build())
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Blink

    internal static SpellDefinition BuildBlink()
    {
        const string NAME = "Blink";

        var featureBlink = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureBlink.AddCustomSubFeatures(new CharacterBeforeTurnEndListenerBlink(featureBlink));

        var conditionBlink = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionBlurred)
            .SetPossessive()
            .SetFeatures(featureBlink)
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.Blink, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(3)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionBlink))
                    .SetParticleEffectParameters(Blur)
                    .Build())
            .AddToDB();
    }

    // at the end of each of the caster's turns a d6 is rolled: on a 4-6 they vanish (banished, as the Time Shift
    // of the Timekeeper does) until the start of their next turn, so nothing can target them in between
    private sealed class CharacterBeforeTurnEndListenerBlink(FeatureDefinition feature) : ICharacterBeforeTurnEndListener
    {
        public void OnCharacterBeforeTurnEnded(GameLocationCharacter locationCharacter)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            if (rulesetCharacter == null ||
                rulesetCharacter.HasConditionOfType(ConditionBanished.Name))
            {
                return;
            }

            var roll = rulesetCharacter.RollDie(
                DieType.D6, RollContext.None, false, AdvantageType.None, out var firstRoll, out var secondRoll);

            // show the d6 on screen like other visible rolls
            rulesetCharacter.ShowDieRoll(
                DieType.D6, firstRoll, secondRoll, advantage: AdvantageType.None, title: feature.GuiPresentation.Title);

            if (roll < 4)
            {
                rulesetCharacter.LogCharacterUsedFeature(feature, "Feedback/&BlinkStays", extra:
                [
                    (ConsoleStyleDuplet.ParameterType.Negative, roll.ToString())
                ]);

                return;
            }

            rulesetCharacter.LogCharacterUsedFeature(feature, "Feedback/&BlinkVanishes");

            // vanishing must not drop the caster's concentration: use the same guard TerminateSpell honours
            var keptConcentration =
                locationCharacter.UsedSpecialFeatures.TryAdd(CharacterActionExtensions.ShouldKeepConcentration, 0);

            rulesetCharacter.InflictCondition(
                ConditionBanished.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.StartOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.Guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                ConditionBanished.Name,
                0,
                0,
                0);

            if (keptConcentration)
            {
                locationCharacter.UsedSpecialFeatures.Remove(CharacterActionExtensions.ShouldKeepConcentration);
            }
        }
    }

    #endregion

    #region Antilife Shell

    internal static SpellDefinition BuildAntilifeShell()
    {
        const string NAME = "AntilifeShell";

        var conditionShell = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionProtectedFromEnergyCold)
            .SetPossessive()
            // a shimmering shell around the caster while the spell lasts
            .CopyParticleReferences(ConditionFireShieldCold)
            .AddCustomSubFeatures(AntilifeShellContext.Marker)
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.AntilifeShell, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(5)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionShell))
                    .SetParticleEffectParameters(ProtectionFromEnergy)
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Forcecage, Flesh to Stone and Imprisonment

    internal static SpellDefinition BuildForcecage()
    {
        const string NAME = "Forcecage";

        var proxy = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxyWallOfForce, $"Proxy{NAME}")
            .SetOrUpdateGuiPresentation(NAME, Category.Spell)
            .AddToDB();

        // the walls keep everything else out, and anything caught inside can't walk through them either
        var conditionCaged = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionRestrained)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(FeatureDefinitionMovementAffinitys.MovementAffinityConditionRestrained)
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.Forcecage, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(7)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    // a 20-foot cube, 100 feet away
                    .SetTargetingData(Side.All, RangeType.Distance, 20, TargetType.Cube, 4)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(conditionCaged),
                        EffectFormBuilder.TopologyForm(TopologyForm.Type.MoveBlocker, true),
                        EffectFormBuilder.TopologyForm(TopologyForm.Type.ProjectileBlocker, true),
                        EffectFormBuilder.Create().SetSummonEffectProxyForm(proxy).Build())
                    .SetParticleEffectParameters(WallOfForce)
                    .Build())
            .AddToDB();
    }

    internal static SpellDefinition BuildFleshToStone()
    {
        const string NAME = "FleshToStone";

        var conditionStoned = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionRestrained, $"Condition{NAME}")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .SetConditionType(ConditionType.Detrimental)
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.FleshToStone, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(6)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .SetConditionForm(conditionStoned, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(Stoneskin)
                    .Build())
            .AddToDB();
    }

    internal static SpellDefinition BuildImprisonment()
    {
        const string NAME = "Imprisonment";

        var conditionImprisoned = ConditionDefinitionBuilder
            .Create(ConditionBanished, $"Condition{NAME}")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.Imprisonment, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(9)
            .SetCastingTime(ActivationTime.Minute1)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 24)
                    .SetTargetingData(Side.All, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionImprisoned, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(Banishment)
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Prismatic Wall and Tsunami

    private static SpellDefinition BuildWall(
        string name,
        int level,
        SchoolOfMagicDefinition school,
        byte[] icon,
        SpellDefinition particles,
        bool blocking,
        int length,
        int thickness,
        params EffectForm[] damageForms)
    {
        // the wall reuses the Wall of Force proxy and blocking, like Wall of Ice
        var proxy = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxyWallOfForce, $"Proxy{name}")
            .SetOrUpdateGuiPresentation(name, Category.Spell)
            .AddToDB();

        var forms = new List<EffectForm>(damageForms)
        {
            EffectFormBuilder.MotionForm(MotionForm.MotionType.PushFromWall),
            EffectFormBuilder.Create().SetSummonEffectProxyForm(proxy).Build()
        };

        if (blocking)
        {
            forms.Add(EffectFormBuilder.TopologyForm(TopologyForm.Type.MoveBlocker, true));
            forms.Add(EffectFormBuilder.TopologyForm(TopologyForm.Type.ProjectileBlocker, true));
        }
        else
        {
            forms.Add(EffectFormBuilder.TopologyForm(TopologyForm.Type.DifficultThrough, false));
        }

        return SpellDefinitionBuilder
            .Create(name)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(name, icon, 128))
            .SetSchoolOfMagic(school)
            .SetSpellLevel(level)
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
                    .SetTargetingData(Side.All, RangeType.Distance, 24, TargetType.WallLine, length, thickness)
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms([.. forms])
                    .SetParticleEffectParameters(particles)
                    .SetImpactEffectParameters(particles)
                    .Build())
            .AddToDB();
    }

    internal static SpellDefinition BuildPrismaticWall()
    {
        EffectForm Layer(string damageType)
        {
            return EffectFormBuilder
                .Create()
                .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                .SetDamageForm(damageType, 6, DieType.D6)
                .Build();
        }

        return BuildWall(
            "PrismaticWall", 9, SchoolOfMagicDefinitions.SchoolAbjuration, Resources.PrismaticWall, PrismaticSpray, true, 20, 2,
            Layer(DamageTypeFire), Layer(DamageTypeAcid), Layer(DamageTypeLightning), Layer(DamageTypePoison),
            Layer(DamageTypeCold));
    }

    internal static SpellDefinition BuildTsunami()
    {
        var spell = BuildWall(
            "Tsunami", 8, SchoolOfMagicDefinitions.SchoolConjuration, Resources.Tsunami, SleetStorm, false, 60, 10,
            EffectFormBuilder
                .Create()
                .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                .SetDamageForm(DamageTypeBludgeoning, 6, DieType.D10)
                .Build());

        spell.EffectDescription.savingThrowAbility = AttributeDefinitions.Strength;

        return spell;
    }

    #endregion

    #region Storm of Vengeance

    internal static SpellDefinition BuildStormOfVengeance()
    {
        const string NAME = "StormOfVengeance";

        var proxy = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxySleetStorm, $"Proxy{NAME}")
            .SetOrUpdateGuiPresentation(NAME, Category.Spell)
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.StormOfVengeance, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(9)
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
                    .SetTargetingData(Side.All, RangeType.Distance, 30, TargetType.Cylinder, 8, 4)
                    .SetRecurrentEffect(
                        RecurrentEffect.OnActivation | RecurrentEffect.OnEnter | RecurrentEffect.OnTurnStart)
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeLightning, 6, DieType.D6)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeThunder, 2, DieType.D6)
                            .Build(),
                        EffectFormBuilder.Create().SetSummonEffectProxyForm(proxy).Build(),
                        EffectFormBuilder.TopologyForm(TopologyForm.Type.SightImpaired, false),
                        EffectFormBuilder.TopologyForm(TopologyForm.Type.DifficultThrough, false))
                    .SetParticleEffectParameters(CallLightning)
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Moment of Prescience

    internal static SpellDefinition BuildMomentOfPrescience()
    {
        const string NAME = "MomentOfPrescience";

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.MomentOfPrescience, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolDivination)
            .SetSpellLevel(8)
            .SetCastingTime(ActivationTime.Reaction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(true)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetParticleEffectParameters(Guidance)
                    .Build())
            .AddToDB();

        spell.AddCustomSubFeatures(new TryAlterOutcomeMomentOfPrescience(spell));

        return spell;
    }

    // a failed saving throw becomes a 20, and so does the roll that would be a lethal hit become a 1.
    // To avoid prompting on every hit, only the attacks that would drop the caster to 0 hit points are offered
    private sealed class TryAlterOutcomeMomentOfPrescience(SpellDefinition spellMomentOfPrescience)
        : ITryAlterOutcomeAttack, ITryAlterOutcomeSavingThrow
    {
        // anything that changes attack rolls
        public int HandlerPriority => -10;

        public IEnumerator OnTryAlterOutcomeAttack(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            ActionModifier actionModifier,
            RulesetAttackMode attackMode,
            RulesetEffect rulesetEffect)
        {
            if (helper != defender ||
                action.AttackRollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                !CanUse(helper) ||
                !WouldKill(defender, (attackMode?.EffectDescription ?? rulesetEffect?.EffectDescription)?.EffectForms))
            {
                yield break;
            }

            // any reaction within an attack flow must use the attacker as waiter
            yield return helper.MyReactToCastSpell(
                spellMomentOfPrescience, attacker, attacker, ReactionValidated, battleManager);

            yield break;

            void ReactionValidated(CharacterActionParams actionParams)
            {
                var rawRoll = action.AttackRoll;

                action.AttackSuccessDelta += 1 - rawRoll;
                action.AttackRoll = 1;
                action.AttackRollOutcome = RollOutcome.CriticalFailure;

                Log(helper, rawRoll, 1);
            }
        }

        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            // the save delta is roll + bonuses - DC, so the raw d20 can be recovered from it
            var rawRoll = savingThrowData.SaveOutcomeDelta + savingThrowData.SaveDC -
                          savingThrowData.SaveBonusAndRollModifier;

            if (helper != defender ||
                rawRoll is < 1 or > 20 ||
                savingThrowData.SaveOutcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure) ||
                !CanUse(helper))
            {
                yield break;
            }

            // any reaction within a saving flow must use the yielder as waiter
            yield return helper.MyReactToCastSpell(
                spellMomentOfPrescience, defender, helper, ReactionValidated, battleManager);

            yield break;

            void ReactionValidated(CharacterActionParams actionParams)
            {
                savingThrowData.SaveOutcomeDelta += 20 - rawRoll;
                savingThrowData.SaveOutcome = savingThrowData.SaveOutcomeDelta >= 0
                    ? RollOutcome.Success
                    : RollOutcome.Failure;

                Log(helper, rawRoll, 20);
            }
        }

        private bool CanUse(GameLocationCharacter helper)
        {
            var rulesetHelper = helper.RulesetCharacter;

            return rulesetHelper is { IsDeadOrDyingOrUnconscious: false } &&
                   helper.CanReact() &&
                   rulesetHelper.AreSpellComponentsValid(spellMomentOfPrescience);
        }

        // the average damage of the effect forms would reduce the creature to 0 hit points
        private static bool WouldKill(GameLocationCharacter target, List<EffectForm> effectForms)
        {
            var rulesetTarget = target.RulesetCharacter;

            if (rulesetTarget == null || effectForms == null)
            {
                return false;
            }

            var damage = effectForms
                .Where(x => x.FormType == EffectForm.EffectFormType.Damage)
                .Sum(x => x.DamageForm.DiceNumber * (DiceMaxValue[(int)x.DamageForm.DieType] + 1) / 2 +
                          x.DamageForm.BonusDamage);

            return damage > 0 && damage >= rulesetTarget.CurrentHitPoints + rulesetTarget.TemporaryHitPoints;
        }

        private void Log(GameLocationCharacter helper, int rawRoll, int newRoll)
        {
            helper.RulesetCharacter.LogCharacterActivatesAbility(
                "Spell/&MomentOfPrescienceTitle",
                "Feedback/&MomentOfPrescienceUsed",
                extra:
                [
                    (ConsoleStyleDuplet.ParameterType.Negative, rawRoll.ToString()),
                    (ConsoleStyleDuplet.ParameterType.Positive, newRoll.ToString())
                ]);
        }
    }

    #endregion

    #region Bigby's Hand

    private const string BigbysHandName = "BigbysHand";

    internal static SpellDefinition BuildBigbysHand()
    {
        const string NAME = BigbysHandName;

        var sprite = Sprites.GetSprite(NAME, Resources.BigbysHand, 128);
        var conditionAttackRoll = BuildSummonSpiritConditionAttackRoll(NAME);
        var attackBase = GetSummonSpiritBaseAttack(Monster("Golem_Clay"), "Attack_Golem_Clay_Slam");
        var sizeLarge = GetDefinition<CharacterSizeDefinition>("Large");
        var hands = new Dictionary<int, MonsterDefinition>();

        // Grasping Hand: escape with a Strength check against the caster's spell save DC, like Grasping Vine
        var conditionGrappled = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Grappled")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionGrappled)
            .SetConditionType(ConditionType.Detrimental)
            .SetParentCondition(ConditionDefinitions.ConditionGrappled)
            .SetFixedAmount((int)AiHelpers.BreakFreeType.DoStrengthCheckAgainstCasterDC)
            .SetBrain(AiHelpers.BuildDecisionPackageBreakFree($"Condition{NAME}Grappled"), true)
            .SetFeatures(
                FeatureDefinitionActionAffinitys.ActionAffinityGrappled,
                FeatureDefinitionMovementAffinitys.MovementAffinityConditionRestrained)
            .AddToDB();

        // Interposing Hand: half cover
        var attributeModifierCover = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifier{NAME}Cover")
            .SetGuiPresentation(Category.Feature)
            .SetModifier(FeatureDefinitionAttributeModifier.AttributeModifierOperation.Additive,
                AttributeDefinitions.ArmorClass, 2)
            .AddToDB();

        var conditionCover = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Cover")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(attributeModifierCover)
            .AddToDB();

        var powerForceful = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}ForcefulHand")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 1, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Strength, false,
                        EffectDifficultyClassComputation.FixedValue, fixedSavingThrowDifficultyClass: 13)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetMotionForm(MotionForm.MotionType.PushFromOrigin, 2)
                            .Build())
                    .SetParticleEffectParameters(Thunderwave)
                    .Build())
            .AddToDB();

        var powerGrasping = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}GraspingHand")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 1, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.FixedValue, fixedSavingThrowDifficultyClass: 13)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionGrappled, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(ShockingGrasp)
                    .Build())
            .AddToDB();

        var powerInterposing = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}InterposingHand")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionCover))
                    .SetParticleEffectParameters(ProtectionFromEnergy)
                    .Build())
            .AddToDB();

        powerForceful.AddCustomSubFeatures(
            new ModifyEffectDescriptionBigbysHand(powerForceful, conditionAttackRoll, ForcefulKind));
        powerGrasping.AddCustomSubFeatures(
            new ModifyEffectDescriptionBigbysHand(powerGrasping, conditionAttackRoll, GraspingKind),
            new PowerOrSpellFinishedByMeBigbysHandGrasping(conditionGrappled, conditionAttackRoll));

        // RAW the hand's Clenched Fist grows by 2d8, and its Grasping Hand by 2d6, for each slot level above 5
        for (var level = 5; level <= 9; level++)
        {
            var attack = BuildSummonSpiritAttack(
                attackBase, $"Attack{NAME}ClenchedFist{level}", $"Attack{NAME}ClenchedFist",
                EffectFormBuilder.DamageForm(DamageTypeForce, 5 + (2 * (level - 5)), DieType.D8));

            var powerCrush = FeatureDefinitionPowerBuilder
                .Create($"Power{NAME}Crush{level}")
                .SetGuiPresentation($"Power{NAME}Crush", Category.Feature, sprite)
                .SetUsesFixed(ActivationTime.BonusAction)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetTargetingData(Side.Enemy, RangeType.Distance, 1, TargetType.IndividualsUnique)
                        .SetRequiredCondition(conditionGrappled)
                        .SetEffectForms(
                            EffectFormBuilder.DamageForm(DamageTypeBludgeoning, 4 + (2 * (level - 5)), DieType.D6))
                        .SetParticleEffectParameters(ShockingGrasp)
                        .Build())
                .AddToDB();

            powerCrush.AddCustomSubFeatures(new ModifyEffectDescriptionBigbysHand(powerCrush, conditionAttackRoll, CrushKind));

            var hand = MonsterDefinitionBuilder
                // no hand model exists in the game: the translucent Spectral Spider (a crawling, many-fingered
                // shape) stands in for the spectral hand
                .Create(MonsterDefinitions.SpectralSpider, $"{NAME}Hand{level}")
                .SetOrUpdateGuiPresentation($"{NAME}Spirit", Category.Monster)
                .SetFeatures(
                    BuildSummonSpiritInitiative(NAME), FeatureDefinitionMoveModes.MoveModeMove12,
                    FeatureDefinitionSenses.SenseNormalVision, FeatureDefinitionSenses.SenseDarkvision12,
                    FeatureDefinitionDamageAffinitys.DamageAffinityPoisonImmunity,
                    FeatureDefinitionDamageAffinitys.DamageAffinityPsychicImmunity,
                    powerForceful, powerGrasping, powerCrush, powerInterposing)
                .SetAttackIterations(new MonsterAttackIteration(attack, 1))
                .SetArmorClass(20)
                .SetAbilityScores(26, 10, 20, 10, 10, 10)
                .SetSavingThrowScores()
                .SetSkillScores()
                .SetStandardHitPoints(40 + (10 * (level - 5)))
                .SetAlignment(MonsterDefinitionBuilder.NeutralAlignment)
                .SetCharacterFamily(CharacterFamilyDefinitions.Construct.Name)
                .SetCreatureTags(NAME)
                .SetChallengeRating(0)
                .NoExperienceGain()
                .SetDroppedLootDefinition(null)
                .SetFullyControlledWhenAllied(true)
                .SetDefaultFaction(FactionDefinitions.Party)
                .SetBestiaryEntry(BestiaryDefinitions.BestiaryEntry.None)
                .SetDungeonMakerPresence(MonsterDefinition.DungeonMaker.None)
                .AddToDB();

            hand.SizeDefinition = sizeLarge;

            hands.Add(level, hand);
        }

        // a single form: no choice window, the hand for the slot level is picked when the spell is cast
        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(5)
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
                            .SetSummonCreatureForm(1, hands[5].Name)
                            .Build())
                    .SetParticleEffectParameters(ConjureElemental)
                    .Build())
            .AddCustomSubFeatures(
                new PowerOrSpellFinishedByMeSummonSpirit(conditionAttackRoll, null),
                new PowerOrSpellFinishedByMeBigbysHandHitPoints(),
                new ModifyEffectDescriptionBigbysHandSummon(NAME, hands))
            .AddToDB();

        return spell;
    }

    // the hand that is summoned depends on the slot level the spell is cast with
    private sealed class ModifyEffectDescriptionBigbysHandSummon(
        string spellName,
        Dictionary<int, MonsterDefinition> hands) : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == spellName;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var slotLevel = rulesetEffect is RulesetEffectSpell { SlotLevel: > 0 } spell ? spell.SlotLevel : 5;
            var summonForm = effectDescription.EffectForms
                .FirstOrDefault(x => x.FormType == EffectForm.EffectFormType.Summon);

            if (summonForm != null && hands.TryGetValue(Math.Min(Math.Max(slotLevel, 5), 9), out var hand))
            {
                summonForm.SummonForm.monsterDefinitionName = hand.Name;
            }

            return effectDescription;
        }
    }

    private const int ForcefulKind = 0;
    private const int GraspingKind = 1;
    private const int CrushKind = 2;

    // the hand's powers use the caster's spell save DC and spellcasting modifier
    private sealed class ModifyEffectDescriptionBigbysHand(
        FeatureDefinitionPower power,
        ConditionDefinition conditionAttackRoll,
        int kind) : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition == power;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var caster = GetCaster(character, conditionAttackRoll);
            var repertoire = caster?.SpellRepertoires.OrderByDescending(x => x.SaveDC).FirstOrDefault();

            if (repertoire == null)
            {
                return effectDescription;
            }

            var modifier = AttributeDefinitions.ComputeAbilityScoreModifier(
                caster.TryGetAttributeValue(repertoire.SpellCastingAbility));

            effectDescription.fixedSavingThrowDifficultyClass = repertoire.SaveDC;

            switch (kind)
            {
                // pushes the target 5 feet plus 5 feet times the spellcasting modifier
                case ForcefulKind:
                    effectDescription.EffectForms
                        .First(x => x.FormType == EffectForm.EffectFormType.Motion)
                        .MotionForm.distance = 1 + Math.Max(0, modifier);
                    break;
                case CrushKind:
                    effectDescription.FindFirstDamageForm().BonusDamage = modifier;
                    break;
            }

            return effectDescription;
        }
    }

    internal static RulesetCharacter GetCaster(RulesetCharacter summon, ConditionDefinition conditionAttackRoll)
    {
        return summon.TryGetConditionOfCategoryAndType(
            AttributeDefinitions.TagEffect, conditionAttackRoll.Name, out var activeCondition)
            ? EffectHelpers.GetCharacterByGuid(activeCondition.SourceGuid)
            : null;
    }

    // the escape check of a grappled target is made against the caster's spell save DC, so the caster is the source
    private sealed class PowerOrSpellFinishedByMeBigbysHandGrasping(
        ConditionDefinition conditionGrappled,
        ConditionDefinition conditionAttackRoll) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var caster = GetCaster(action.ActingCharacter.RulesetCharacter, conditionAttackRoll);

            if (caster == null)
            {
                yield break;
            }

            foreach (var target in action.ActionParams.TargetCharacters)
            {
                if (target.RulesetCharacter != null &&
                    target.RulesetCharacter.TryGetConditionOfCategoryAndType(
                        AttributeDefinitions.TagEffect, conditionGrappled.Name, out var activeCondition))
                {
                    activeCondition.sourceGuid = caster.Guid;
                }
            }
        }
    }

    // RAW the hand has the caster's hit point maximum
    private sealed class PowerOrSpellFinishedByMeBigbysHandHitPoints : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action is not CharacterActionCastSpell actionCastSpell)
            {
                yield break;
            }

            var rulesetCaster = action.ActingCharacter.RulesetCharacter;
            var maxHitPoints = rulesetCaster.TryGetAttributeValue(AttributeDefinitions.HitPoints);

            foreach (var rulesetSpirit in EffectHelpers.GetSummonedCreatures(actionCastSpell.ActiveSpell))
            {
                rulesetSpirit.GetAttribute(AttributeDefinitions.HitPoints).BaseValue = maxHitPoints;
                rulesetSpirit.RefreshAll();
                rulesetSpirit.currentHitPoints = maxHitPoints;
            }
        }
    }

    #endregion

    #region Summon Construct, Aberration and Fiend

    // ---- shared parts of the summon spells above Summon Undead, built the same way for every school

    private static SpellDefinition BuildSummonSubSpell(
        string spellName,
        string form,
        int level,
        int spellLevel,
        MonsterDefinition spirit,
        SchoolOfMagicDefinition school,
        AssetReferenceSprite sprite,
        SpellDefinition particleSource,
        ConditionDefinition conditionAttackRoll,
        ConditionDefinition conditionSaveDC)
    {
        var subSpell = SpellDefinitionBuilder
            .Create($"{spellName}{form}{level}")
            .SetGuiPresentation($"{spellName}{form}", Category.Spell, sprite)
            .SetSchoolOfMagic(school)
            .SetSpellLevel(spellLevel)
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
                    .SetParticleEffectParameters(particleSource)
                    .Build())
            .AddCustomSubFeatures(new PowerOrSpellFinishedByMeSummonSpirit(conditionAttackRoll, conditionSaveDC))
            .AddToDB();

        UpcastConjureElementalAndFey.RegisterSlotLevelSubspell(subSpell, level);

        return subSpell;
    }

    private static SpellDefinition BuildSummonParentSpell(
        string name,
        int spellLevel,
        SchoolOfMagicDefinition school,
        AssetReferenceSprite sprite,
        List<SpellDefinition> subSpells)
    {
        return SpellDefinitionBuilder
            .Create(name)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(school)
            .SetSpellLevel(spellLevel)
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

    private static MonsterDefinition BuildSummonSpirit(
        string spellName,
        string form,
        int level,
        MonsterDefinition baseMonster,
        MonsterAttackDefinition attack,
        int armorClass,
        int hitPoints,
        int[] abilityScores,
        string family,
        CharacterSizeDefinition size,
        FeatureDefinition[] features)
    {
        var spirit = MonsterDefinitionBuilder
            .Create(baseMonster, $"{spellName}{form}Spirit{level}")
            .SetOrUpdateGuiPresentation($"{spellName}{form}Spirit", Category.Monster)
            .SetFeatures(features)
            .SetAttackIterations(new MonsterAttackIteration(attack, level / 2))
            .SetArmorClass(armorClass)
            .SetAbilityScores(abilityScores[0], abilityScores[1], abilityScores[2], abilityScores[3],
                abilityScores[4], abilityScores[5])
            .SetSavingThrowScores()
            .SetSkillScores()
            .SetStandardHitPoints(hitPoints)
            .SetAlignment(MonsterDefinitionBuilder.NeutralAlignment)
            .SetCharacterFamily(family)
            .SetCreatureTags(spellName)
            .SetChallengeRating(0)
            .NoExperienceGain()
            .SetDroppedLootDefinition(null)
            .SetFullyControlledWhenAllied(true)
            .SetDefaultFaction(FactionDefinitions.Party)
            .SetBestiaryEntry(BestiaryDefinitions.BestiaryEntry.None)
            .SetDungeonMakerPresence(MonsterDefinition.DungeonMaker.None)
            .AddToDB();

        spirit.SizeDefinition = size;

        return spirit;
    }

    // Summon Construct

    internal static SpellDefinition BuildSummonConstruct()
    {
        const string NAME = "SummonConstruct";

        var sprite = Sprites.GetSprite(NAME, Resources.SummonConstruct, 128);
        var conditionAttackRoll = BuildSummonSpiritConditionAttackRoll(NAME);

        var featureHeatedBody = FeatureDefinitionBuilder
            .Create($"Feature{NAME}HeatedBody")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new PhysicalAttackFinishedOnMeHeatedBody())
            .AddToDB();

        var commonFeatures = new[]
        {
            BuildSummonSpiritInitiative(NAME), FeatureDefinitionMoveModes.MoveModeMove6,
            FeatureDefinitionSenses.SenseNormalVision, FeatureDefinitionSenses.SenseDarkvision12,
            FeatureDefinitionDamageAffinitys.DamageAffinityPoisonResistance,
            FeatureDefinitionConditionAffinitys.ConditionAffinityCharmImmunity,
            FeatureDefinitionConditionAffinitys.ConditionAffinityExhaustionImmunity,
            FeatureDefinitionConditionAffinitys.ConditionAffinityFrightenedImmunity,
            FeatureDefinitionConditionAffinitys.ConditionAffinityPoisonImmunity,
            GetSummonSpiritConditionImmunity(ConditionDefinitions.ConditionParalyzed)
        };

        var forms = new (string Name, MonsterDefinition Model, FeatureDefinition Extra)[]
        {
            ("Clay", Monster("Golem_Clay"), null), ("Metal", Monster("Golem_Iron"), featureHeatedBody),
            ("Stone", Monster("Golem_Stone"), null)
        };

        var attackBase = GetSummonSpiritBaseAttack(Monster("Golem_Clay"), "Attack_Golem_Clay_Slam");
        var size = CharacterSizeDefinitions.Medium;
        var subSpells = new List<SpellDefinition>();

        // RAW the spell's level sets the spirit's stats, so build one spirit per form and slot level
        for (var level = 4; level <= 9; level++)
        {
            foreach (var (form, model, extra) in forms)
            {
                var attack = BuildSummonSpiritAttack(
                    attackBase, $"Attack{NAME}{form}Slam{level}", $"Attack{NAME}Slam",
                    EffectFormBuilder.DamageForm(DamageTypeBludgeoning, 1, DieType.D8, 4 + level));

                var spirit = BuildSummonSpirit(
                    NAME, form, level, model, attack, 13 + level, 40 + (15 * (level - 4)),
                    [18, 10, 18, 14, 11, 5], CharacterFamilyDefinitions.Construct.Name, size,
                    extra == null ? commonFeatures : [.. commonFeatures, extra]);

                subSpells.Add(BuildSummonSubSpell(
                    NAME, form, level, 4, spirit, SchoolOfMagicDefinitions.SchoolConjuration, sprite, ConjureElemental,
                    conditionAttackRoll, null));
            }
        }

        return BuildSummonParentSpell(NAME, 4, SchoolOfMagicDefinitions.SchoolConjuration, sprite, subSpells);
    }

    // Heated Body: a creature that hits the spirit with a melee attack takes 1d10 fire damage
    private sealed class PhysicalAttackFinishedOnMeHeatedBody : IPhysicalAttackFinishedOnMe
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
            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                attackMode == null ||
                attackMode.Ranged ||
                attacker.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                defender.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            var roll = defender.RulesetCharacter
                .RollDie(DieType.D10, RollContext.None, false, AdvantageType.None, out _, out _);

            PsionDisciplines.InflictDamage(defender, attacker, roll, DamageTypeFire);
        }
    }

    // Summon Aberration

    internal static SpellDefinition BuildSummonAberration()
    {
        const string NAME = "SummonAberration";

        var sprite = Sprites.GetSprite(NAME, Resources.SummonAberration, 128);
        var conditionAttackRoll = BuildSummonSpiritConditionAttackRoll(NAME);

        var commonFeatures = new[]
        {
            BuildSummonSpiritInitiative(NAME), FeatureDefinitionMoveModes.MoveModeMove6,
            FeatureDefinitionSenses.SenseNormalVision, FeatureDefinitionSenses.SenseDarkvision12,
            FeatureDefinitionDamageAffinitys.DamageAffinityPsychicImmunity
        };

        var subSpells = new List<SpellDefinition>();
        var dryad = Monster("Mutant_Dryad");

        // RAW the spell's level sets the spirit's stats, so build one spirit per form and slot level
        for (var level = 4; level <= 9; level++)
        {
            var bonus = 3 + level;

            var eyeRay = BuildSummonSpiritAttack(
                dryad.AttackIterations[dryad.AttackIterations.Count - 1].MonsterAttackDefinition,
                $"Attack{NAME}EyeRay{level}", $"Attack{NAME}EyeRay",
                EffectFormBuilder.DamageForm(DamageTypePsychic, 1, DieType.D8, bonus));

            // range 150 ft
            eyeRay.closeRange = 30;
            eyeRay.maxRange = 30;

            var beholderkin = BuildSummonSpirit(
                NAME, "Beholderkin", level, dryad, eyeRay, 11 + level, 40 + (10 * (level - 4)),
                [10, 10, 15, 16, 10, 6], "Aberration", CharacterSizeDefinitions.Medium,
                [.. commonFeatures, FeatureDefinitionMoveModes.MoveModeFly6]);

            var mindFlayer = BuildSummonSpirit(
                NAME, "MindFlayer", level, Monster("Mutant_Zombie"),
                BuildSummonSpiritAttack(
                    GetSummonSpiritBaseAttack(Monster("Mutant_Zombie"), "Attack_Zombie_Slam"),
                    $"Attack{NAME}PsychicSlam{level}", $"Attack{NAME}PsychicSlam",
                    EffectFormBuilder.DamageForm(DamageTypePsychic, 1, DieType.D8, bonus)),
                11 + level, 40 + (10 * (level - 4)), [16, 10, 15, 16, 10, 6],
                "Aberration", CharacterSizeDefinitions.Medium, commonFeatures);

            var slaad = BuildSummonSpirit(
                NAME, "Slaad", level, Monster("Mutant_Troll"),
                BuildSummonSpiritAttack(
                    GetSummonSpiritBaseAttack(Monster("Mutant_Troll"), string.Empty),
                    $"Attack{NAME}Claws{level}", $"Attack{NAME}Claws",
                    EffectFormBuilder.DamageForm(DamageTypeSlashing, 1, DieType.D10, bonus)),
                11 + level, 40 + (10 * (level - 4)), [16, 10, 15, 16, 10, 6],
                "Aberration", CharacterSizeDefinitions.Medium, commonFeatures);

            foreach (var (form, spirit) in new[] { ("Beholderkin", beholderkin), ("MindFlayer", mindFlayer), ("Slaad", slaad) })
            {
                subSpells.Add(BuildSummonSubSpell(
                    NAME, form, level, 4, spirit, SchoolOfMagicDefinitions.SchoolConjuration, sprite, ConjureElemental,
                    conditionAttackRoll, null));
            }
        }

        return BuildSummonParentSpell(NAME, 4, SchoolOfMagicDefinitions.SchoolConjuration, sprite, subSpells);
    }

    // Summon Fiend

    internal static SpellDefinition BuildSummonFiend()
    {
        const string NAME = "SummonFiend";

        var sprite = Sprites.GetSprite(NAME, Resources.SummonFiend, 128);
        var conditionAttackRoll = BuildSummonSpiritConditionAttackRoll(NAME);

        var commonFeatures = new[]
        {
            BuildSummonSpiritInitiative(NAME), FeatureDefinitionMoveModes.MoveModeMove8,
            FeatureDefinitionSenses.SenseNormalVision, FeatureDefinitionSenses.SenseDarkvision12,
            FeatureDefinitionDamageAffinitys.DamageAffinityFireResistance,
            FeatureDefinitionDamageAffinitys.DamageAffinityPoisonImmunity,
            FeatureDefinitionConditionAffinitys.ConditionAffinityPoisonImmunity
        };

        var sizeLarge = GetDefinition<CharacterSizeDefinition>("Large");
        var hezrou = Monster("Hezrou_Small");
        var incubus = Monster("Incubus_MonsterDefinition");
        var vrockling = Monster("Vrockling_MonsterDefinition");
        var subSpells = new List<SpellDefinition>();

        // RAW the spell's level sets the spirit's stats, so build one spirit per form and slot level
        for (var level = 6; level <= 9; level++)
        {
            var bonus = 3 + level;
            var extraHitPoints = 15 * (level - 6);

            var bite = BuildSummonSpiritAttack(
                hezrou.AttackIterations[0].MonsterAttackDefinition,
                $"Attack{NAME}Bite{level}", $"Attack{NAME}Bite",
                EffectFormBuilder.DamageForm(DamageTypeNecrotic, 1, DieType.D12, bonus));

            var claws = BuildSummonSpiritAttack(
                vrockling.AttackIterations[vrockling.AttackIterations.Count - 1].MonsterAttackDefinition,
                $"Attack{NAME}Claws{level}", $"Attack{NAME}Claws",
                EffectFormBuilder.DamageForm(DamageTypeSlashing, 1, DieType.D8, bonus));

            var fieryStrike = BuildSummonSpiritAttack(
                incubus.AttackIterations[incubus.AttackIterations.Count - 1].MonsterAttackDefinition,
                $"Attack{NAME}FieryStrike{level}", $"Attack{NAME}FieryStrike",
                EffectFormBuilder.DamageForm(DamageTypeFire, 2, DieType.D6, bonus));

            // range 150 ft
            fieryStrike.closeRange = 30;
            fieryStrike.maxRange = 30;

            var demon = BuildSummonSpirit(
                NAME, "Demon", level, hezrou, bite, 12 + level, 50 + extraHitPoints, [13, 16, 15, 10, 10, 16],
                "Fiend", sizeLarge, commonFeatures);

            var devil = BuildSummonSpirit(
                NAME, "Devil", level, incubus, fieryStrike, 12 + level, 40 + extraHitPoints,
                [13, 16, 15, 10, 10, 16], "Fiend", sizeLarge,
                [.. commonFeatures, FeatureDefinitionMoveModes.MoveModeFly12]);

            var yugoloth = BuildSummonSpirit(
                NAME, "Yugoloth", level, vrockling, claws, 12 + level, 60 + extraHitPoints,
                [13, 16, 15, 10, 10, 16], "Fiend", sizeLarge, commonFeatures);

            foreach (var (form, spirit) in new[] { ("Demon", demon), ("Devil", devil), ("Yugoloth", yugoloth) })
            {
                subSpells.Add(BuildSummonSubSpell(
                    NAME, form, level, 6, spirit, SchoolOfMagicDefinitions.SchoolConjuration, sprite, ConjureElemental,
                    conditionAttackRoll, null));
            }
        }

        return BuildSummonParentSpell(NAME, 6, SchoolOfMagicDefinitions.SchoolConjuration, sprite, subSpells);
    }

    #endregion
}
