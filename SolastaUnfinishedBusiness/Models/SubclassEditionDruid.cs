using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Druid circle features
internal static class SubclassEditionDruid
{
    private static readonly ValidatorsValidatePowerUse WildShaped =
        new(ValidatorsCharacter.HasAnyOfConditions(ConditionDefinitions.ConditionWildShapeSubstituteForm.Name));

    //
    // Moon: Circle Forms (2024): Temporary Hit Points equal to three times your Druid level when you assume a Wild
    // Shape form. The Armor Class and Challenge Rating parts are not supported
    //

    internal static FeatureDefinition BuildCircleForms()
    {
        return FeatureDefinitionBuilder
            .Create("FeatureCircleOfTheNightCircleForms2024")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new CircleFormsTemporaryHitPoints())
            .AddToDB();
    }

    internal sealed class CircleFormsTemporaryHitPoints : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition power)
        {
            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;
            var levels = rulesetCharacter?.GetSubclassLevel(CharacterClassDefinitions.Druid, "CircleOfTheNight") ?? 0;

            if (levels == 0 || !SubclassEditionContext.Uses2024)
            {
                yield break;
            }

            rulesetCharacter.ReceiveTemporaryHitPoints(
                levels * 3, DurationType.UntilLongRest, 0, TurnOccurenceType.StartOfTurn, rulesetCharacter.Guid);
        }
    }

    //
    // Moon: Improved Circle Forms (2024): in a Wild Shape form you add your Wisdom modifier to Constitution saving
    // throws. The Radiant damage option of your attacks is not supported
    //

    internal static FeatureDefinition BuildImprovedCircleForms()
    {
        return FeatureDefinitionBuilder
            .Create("FeatureCircleOfTheNightImprovedCircleForms2024")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ImprovedCircleFormsSavingThrow())
            .AddToDB();
    }

    private sealed class ImprovedCircleFormsSavingThrow : IRollSavingThrowInitiated
    {
        public void OnSavingThrowInitiated(
            RulesetActor rulesetActorCaster,
            RulesetActor rulesetActorDefender,
            ref int saveBonus,
            ref string abilityScoreName,
            BaseDefinition sourceDefinition,
            System.Collections.Generic.List<TrendInfo> modifierTrends,
            System.Collections.Generic.List<TrendInfo> advantageTrends,
            ref int rollModifier,
            ref int saveDC,
            ref bool hasHitVisual,
            RollOutcome outcome,
            int outcomeDelta,
            System.Collections.Generic.List<EffectForm> effectForms)
        {
            if (abilityScoreName != AttributeDefinitions.Constitution ||
                rulesetActorDefender is not RulesetCharacter defender ||
                !defender.HasConditionOfType(ConditionDefinitions.ConditionWildShapeSubstituteForm.Name))
            {
                return;
            }

            var hero = defender.GetOriginalHero();

            if (hero == null || hero.GetSubclassLevel(CharacterClassDefinitions.Druid, "CircleOfTheNight") < 6)
            {
                return;
            }

            saveBonus += AttributeDefinitions.ComputeAbilityScoreModifier(
                hero.TryGetAttributeValue(AttributeDefinitions.Wisdom));
        }
    }

    //
    // Moon: Moonlight Step (2024): Bonus Action teleport up to 30 feet and Advantage on the next attack roll, Wisdom
    // modifier uses per long rest (restoring uses with spell slots is not supported)
    //

    internal static FeatureDefinitionPower BuildMoonlightStep()
    {
        var conditionAdvantage = ConditionDefinitionBuilder
            .Create("ConditionCircleOfTheNightMoonlightStep")
            .SetGuiPresentation("PowerCircleOfTheNightMoonlightStep", Category.Feature,
                ConditionDefinitions.ConditionTrueStrike)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create("CombatAffinityCircleOfTheNightMoonlightStep")
                    .SetGuiPresentationNoContent(true)
                    .SetMyAttackAdvantage(AdvantageType.Advantage)
                    .AddToDB())
            .SetSpecialInterruptions(ConditionInterruption.Attacks)
            .AddToDB();

        var effect = EffectDescriptionBuilder.Create(SpellDefinitions.MistyStep).Build();

        effect.EffectForms.Add(EffectFormBuilder.ConditionForm(
            conditionAdvantage, ConditionForm.ConditionOperation.Add, true, true));

        return FeatureDefinitionPowerBuilder
            .Create("PowerCircleOfTheNightMoonlightStep")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.MistyStep)
            .SetUsesAbilityBonus(ActivationTime.BonusAction, RechargeRate.LongRest, AttributeDefinitions.Wisdom)
            .SetEffectDescription(effect)
            .AddToDB();
    }

    //
    // Moon: Lunar Form (2024): once per turn, 2d10 extra Radiant damage with a Wild Shape form's attack
    //

    internal static FeatureDefinition BuildLunarForm()
    {
        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create("AdditionalDamageCircleOfTheNightLunarForm")
            .SetGuiPresentation("FeatureCircleOfTheNightLunarForm2024", Category.Feature)
            .SetNotificationTag("LunarForm")
            .SetDamageDice(DieType.D10, 2)
            .SetSpecificDamageType(DamageTypeRadiant)
            .SetFrequencyLimit(FeatureLimitedUsage.OncePerTurn)
            .SetAttackOnly()
            .AddToDB();

        additionalDamage.AddCustomSubFeatures(
            new ValidateDefinitionApplication(
                ValidatorsCharacter.HasAnyOfConditions(ConditionDefinitions.ConditionWildShapeSubstituteForm.Name)));

        return FeatureDefinitionBuilder
            .Create("FeatureCircleOfTheNightLunarForm2024")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(additionalDamage)
            .AddToDB();
    }

    //
    // Land (2024): four land types picked when the circle is chosen (the PDF changes it on every Long Rest, not
    // supported). Each one gives its Circle spells, cantrips and the Nature's Ward resistance (level 10)
    //

    private static FeatureDefinition BuildLandType(
        string landName,
        string resistanceDamageType,
        FeatureDefinitionDamageAffinity resistance,
        SpellDefinition[] cantrips,
        params FeatureDefinitionAutoPreparedSpells.AutoPreparedSpellsGroup[] groups)
    {
        var autoPrepared = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpellsCircleLand{landName}2024")
            .SetGuiPresentation($"FeatureSetCircleLand{landName}2024", Category.Feature)
            .SetAutoTag("Circle")
            .SetPreparedSpellGroups(groups)
            .SetSpellcastingClass(CharacterClassDefinitions.Druid)
            .AddToDB();

        var ward = FeatureDefinitionDamageAffinityBuilder
            .Create(resistance, $"DamageAffinityCircleLandNaturesWard{landName}2024")
            .SetGuiPresentation("FeatureSetCircleLandNaturesWard2024", Category.Feature)
            .AddCustomSubFeatures(new ValidateDefinitionApplication(c =>
                c.GetSubclassLevel(CharacterClassDefinitions.Druid, "CircleLand") >= 10))
            .AddToDB();

        _ = resistanceDamageType;

        var set = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSetCircleLand{landName}2024")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(autoPrepared, ward);

        if (cantrips.Length > 0)
        {
            set.AddFeatureSet(FeatureDefinitionBonusCantripsBuilder
                .Create($"BonusCantripsCircleLand{landName}2024")
                .SetGuiPresentationNoContent(true)
                .SetBonusCantrips(cantrips)
                .AddToDB());
        }

        return set.AddToDB();
    }

    internal static FeatureDefinitionFeatureSet BuildLandChoice(
        System.Func<string[], SpellDefinition[]> spells,
        System.Func<int, SpellDefinition[], FeatureDefinitionAutoPreparedSpells.AutoPreparedSpellsGroup> group)
    {
        SpellDefinition[] S(params string[] names)
        {
            return spells(names);
        }

        var arid = BuildLandType("Arid", "Fire", FeatureDefinitionDamageAffinitys.DamageAffinityFireResistance,
            S("FireBolt"),
            group(3, S("Blur", "BurningHands")), group(5, S("Fireball")), group(7, S("Blight")),
            group(9, S("WallOfStone")));
        var polar = BuildLandType("Polar", "Cold", FeatureDefinitionDamageAffinitys.DamageAffinityColdResistance,
            S("RayOfFrost"),
            group(3, S("FogCloud", "HoldPerson")), group(5, S("SleetStorm")), group(7, S("IceStorm")),
            group(9, S("ConeOfCold")));
        var temperate = BuildLandType("Temperate", "Lightning",
            FeatureDefinitionDamageAffinitys.DamageAffinityLightningResistance,
            S("ShockingGrasp"),
            group(3, S("MistyStep", "Sleep")), group(5, S("LightningBolt")), group(7, S("FreedomOfMovement")),
            group(9, S("TreeStride")));
        var tropical = BuildLandType("Tropical", "Poison", FeatureDefinitionDamageAffinitys.DamageAffinityPoisonResistance,
            S("AcidSplash"),
            group(3, S("RayOfSickness", "Web")), group(5, S("StinkingCloud")), group(7, S("Polymorph")),
            group(9, S("InsectPlague")));

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetCircleLandCircleSpells2024")
            .SetGuiPresentation(Category.Feature)
            .SetMode(FeatureDefinitionFeatureSet.FeatureSetMode.Exclusion)
            .AddFeatureSet(arid, polar, temperate, tropical)
            .AddToDB();
    }

    internal static FeatureDefinition BuildNaturesWard()
    {
        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetCircleLandNaturesWard2024")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(FeatureDefinitionConditionAffinitys.ConditionAffinityPoisonImmunity)
            .AddToDB();
    }

    //
    // Land's Aid (2024): Magic action, spend a Wild Shape use, 2d6 Necrotic to enemies in a 10 feet sphere (Constitution
    // save for half) and one ally within 60 feet regains 2d6 Hit Points. 3d6 at level 10 and 4d6 at level 14
    //

    internal static FeatureDefinitionPower BuildLandsAid()
    {
        var powerHeal = FeatureDefinitionPowerBuilder
            .Create("PowerCircleLandLandsAidHeal")
            .SetGuiPresentation("PowerCircleLandLandsAid", Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetHealingForm(
                                HealingComputation.Dice, 0, DieType.D6, 2, false, HealingCap.MaximumHitPoints)
                            .SetDiceAdvancement(LevelSourceType.ClassLevel, 0, 20, (1, 2), (10, 3), (14, 4))
                            .Build())
                    .SetImpactEffectParameters(SpellDefinitions.CureWounds)
                    .Build())
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create("PowerCircleLandLandsAid")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.CureWounds)
            .SetUsesFixed(ActivationTime.Action)
            .SetExplicitAbilityScore(AttributeDefinitions.Wisdom)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.Sphere, 2)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeNecrotic, 2, DieType.D6)
                            .SetDiceAdvancement(LevelSourceType.ClassLevel, 0, 20, (1, 2), (10, 3), (14, 4))
                            .Build())
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(
            new Tabletop2024Context.CustomBehaviorSpendWildShape(1),
            new LandsAidHealing(powerHeal));

        return power;
    }

    private sealed class LandsAidHealing(FeatureDefinitionPower powerHeal) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var caster = action.ActingCharacter;
            var rulesetCaster = caster.RulesetCharacter;
            var candidates = new List<GameLocationCharacter> { caster };

            candidates.AddRange(Gui.Battle?.AllContenders
                                    .Where(x => x != caster && !x.IsOppositeSide(caster.Side) &&
                                                x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                                                caster.IsWithinRange(x, 12)) ??
                                [.. ServiceRepository.GetService<IGameLocationCharacterService>().PartyCharacters
                                    .Where(x => x != caster && caster.IsWithinRange(x, 12))]);

            var selected = 0;

            if (candidates.Count > 1)
            {
                var options = candidates.Select(x => (x.Name, true)).ToList();

                yield return caster.MyReactToSelectOption(
                    caster, "LandsAid", "CustomReactionLandsAidDescription".Localized(Category.Reaction), options,
                    option => selected = option);
            }

            caster.MyExecuteActionPowerNoCost(PowerProvider.Get(powerHeal, rulesetCaster), candidates[selected]);
        }
    }

    //
    // Nature's Sanctuary (2024): Magic action, spend a Wild Shape use, for one minute you and your allies in a 15 feet
    // cube within 120 feet get +2 Armor Class (Half Cover). The land resistance and moving the cube are not supported
    //

    internal static FeatureDefinitionPower BuildNaturesSanctuary()
    {
        var condition = ConditionDefinitionBuilder
            .Create("ConditionCircleLandNaturesSanctuary2024")
            .SetGuiPresentation("PowerCircleLandNaturesSanctuary2024", Category.Feature,
                ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionAttributeModifierBuilder
                    .Create("AttributeModifierCircleLandNaturesSanctuary2024")
                    .SetGuiPresentationNoContent(true)
                    .SetModifier(FeatureDefinitionAttributeModifier.AttributeModifierOperation.Additive,
                        AttributeDefinitions.ArmorClass, 2)
                    .AddToDB())
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create("PowerCircleLandNaturesSanctuary2024")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Barkskin)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 24, TargetType.Cube, 3)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(new Tabletop2024Context.CustomBehaviorSpendWildShape(1));

        return power;
    }
}
