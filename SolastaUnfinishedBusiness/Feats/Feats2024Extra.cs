using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Validators;
using static ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionAttributeModifiers;

namespace SolastaUnfinishedBusiness.Feats;

// New feats from the 2024 Player's Handbook (and the 2024 books) that did not exist in the fork.
// Every feat here is registered in Feats2024Set, so it stays visible when only 2024 feats are shown.
internal static partial class Feats2024Extra
{
    private static readonly (string Suffix, string Attribute, FeatureDefinitionAttributeModifier Asi)[] Abilities =
    [
        ("Str", AttributeDefinitions.Strength, AttributeModifierCreed_Of_Einar),
        ("Dex", AttributeDefinitions.Dexterity, AttributeModifierCreed_Of_Misaye),
        ("Con", AttributeDefinitions.Constitution, AttributeModifierCreed_Of_Arun),
        ("Int", AttributeDefinitions.Intelligence, AttributeModifierCreed_Of_Pakri),
        ("Wis", AttributeDefinitions.Wisdom, AttributeModifierCreed_Of_Maraike),
        ("Cha", AttributeDefinitions.Charisma, AttributeModifierCreed_Of_Solasta)
    ];

    internal static void CreateFeats(List<FeatDefinition> feats)
    {
        BuildResilient(feats);
        BuildDurable(feats);
        BuildArmorTrainingFeats(feats);
        BuildSpeedy(feats);
        BuildUnarmedFighting(feats);
        BuildThrownWeaponFighting(feats);
        BuildVariants(feats);
    }

    // one feat per ability score choice plus the group that offers them, with Level 4+ as prerequisite
    private static FeatDefinition BuildAbilityGroup(
        List<FeatDefinition> feats,
        string name,
        string[] suffixes,
        Func<(string Suffix, string Attribute), FeatureDefinition[]> extraFeatures,
        int abilityScorePrerequisite = 0,
        Action<FeatDefinitionWithPrerequisitesBuilder, string> customize = null)
    {
        var family = name;
        var variants = new List<FeatDefinition>();

        foreach (var (suffix, attribute, asi) in Abilities.Where(x => suffixes.Contains(x.Suffix)))
        {
            var builder = FeatDefinitionWithPrerequisitesBuilder
                .Create($"Feat{name}{suffix}")
                .SetGuiPresentation(Category.Feat)
                .SetFeatures([asi, .. extraFeatures((suffix, attribute))])
                .SetValidators(ValidatorsFeat.IsLevel4)
                .SetFeatFamily(family);

            if (abilityScorePrerequisite > 0)
            {
                builder.SetAbilityScorePrerequisite(attribute, abilityScorePrerequisite);
            }

            customize?.Invoke(builder, suffix);

            variants.Add(builder.AddToDB());
        }

        feats.AddRange(variants);

        return Feats2024Set.Add(GroupFeats.MakeGroupWithPreRequisite(
            $"FeatGroup{name}", family, ValidatorsFeat.IsLevel4, [.. variants]));
    }

    #region Resilient

    private static void BuildResilient(List<FeatDefinition> feats)
    {
        const string NAME = "Resilient";

        BuildAbilityGroup(
            feats,
            NAME,
            ["Str", "Dex", "Con", "Int", "Wis", "Cha"],
            x =>
            [
                FeatureDefinitionProficiencyBuilder
                    .Create($"ProficiencyFeat{NAME}{x.Suffix}")
                    .SetGuiPresentationNoContent(true)
                    .SetProficiencies(ProficiencyType.SavingThrow, x.Attribute)
                    .AddToDB()
            ],
            customize: (builder, suffix) =>
            {
                var attribute = Abilities.First(y => y.Suffix == suffix).Attribute;

                // the ability must be one in which the hero lacks saving throw proficiency
                builder.SetValidators((_, hero) =>
                {
                    var guiFormat = Gui.Format(
                        "Tooltip/&PreReqLacksSavingThrowProficiency",
                        Gui.Localize($"Rules/&{attribute}Title"));

                    return hero.IsProficientWithSavingThrow(attribute)
                        ? (false, Gui.Colorize(guiFormat, Gui.ColorFailure))
                        : (true, guiFormat);
                });
            });
    }

    #endregion

    #region Durable

    private static void BuildDurable(List<FeatDefinition> feats)
    {
        const string NAME = "FeatDurable";

        var conditionSpeedyRecovery = ConditionDefinitionBuilder
            .Create($"Condition{NAME}SpeedyRecovery")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        // heals with one Hit Die as a Bonus Action, using the same die choice as spending a Hit Die on a rest
        var powerSpeedyRecovery = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}SpeedyRecovery")
            .SetGuiPresentation(Category.Feature, DatabaseHelper.SpellDefinitions.CureWounds)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionSpeedyRecovery))
                    .Build())
            .AddToDB();

        powerSpeedyRecovery.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(character =>
                character.GetOriginalHero() is { } hero &&
                hero.RemainingHitDiceCount() > 0 &&
                hero.MissingHitPoints > 0),
            new PowerOrSpellFinishedByMeSpeedyRecovery());

        var feat = FeatDefinitionWithPrerequisitesBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(
                AttributeModifierCreed_Of_Arun,
                FeatureDefinitionDeathSavingThrowAffinitys.DeathSavingThrowAffinityBeaconOfHope,
                powerSpeedyRecovery)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .AddToDB();

        feats.Add(feat);
        Feats2024Set.Add(feat);
    }

    private sealed class PowerOrSpellFinishedByMeSpeedyRecovery : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var hero = action.ActingCharacter.RulesetCharacter.GetOriginalHero();

            if (hero == null || hero.RemainingHitDiceCount() == 0)
            {
                yield break;
            }

            // heals the number rolled on the expended Hit Die, without the Constitution modifier
            var dieType = ArcanaUnleashedFeats.ExpendHitDie(hero);

            if (dieType == DieType.D1)
            {
                yield break;
            }

            EffectHelpers.StartVisualEffect(
                action.ActingCharacter, action.ActingCharacter,
                DatabaseHelper.SpellDefinitions.CureWounds, EffectHelpers.EffectType.Effect);

            var roll = ((RulesetActor)hero).RollDie(
                dieType, RollContext.HealValueRoll, false, AdvantageType.None, out _, out _);

            hero.ReceiveHealing(roll, true, hero.Guid);
        }
    }

    #endregion

    #region Armor and weapon training feats

    private static void BuildArmorTrainingFeats(List<FeatDefinition> feats)
    {
        var proficiencyLight = FeatureDefinitionProficiencyBuilder
            .Create("ProficiencyFeatLightlyArmored")
            .SetGuiPresentationNoContent(true)
            .SetProficiencies(ProficiencyType.Armor, EquipmentDefinitions.LightArmorCategory,
                EquipmentDefinitions.ShieldCategory)
            .AddToDB();

        var proficiencyHeavy = FeatureDefinitionProficiencyBuilder
            .Create("ProficiencyFeatHeavilyArmored")
            .SetGuiPresentationNoContent(true)
            .SetProficiencies(ProficiencyType.Armor, EquipmentDefinitions.HeavyArmorCategory)
            .AddToDB();

        var proficiencyMartial = FeatureDefinitionProficiencyBuilder
            .Create("ProficiencyFeatMartialWeaponTraining")
            .SetGuiPresentationNoContent(true)
            .SetProficiencies(ProficiencyType.Weapon, EquipmentDefinitions.MartialWeaponCategory)
            .AddToDB();

        BuildAbilityGroup(feats, "LightlyArmored", ["Str", "Dex"], _ => [proficiencyLight]);

        BuildAbilityGroup(
            feats,
            "HeavilyArmored",
            ["Str", "Con"],
            _ => [proficiencyHeavy],
            customize: (builder, _) => builder.SetArmorProficiencyPrerequisite(EquipmentDefinitions.MediumArmorCategory));

        BuildAbilityGroup(feats, "MartialWeaponTraining", ["Str", "Dex"], _ => [proficiencyMartial]);
    }

    #endregion

    #region Speedy

    private static void BuildSpeedy(List<FeatDefinition> feats)
    {
        const string NAME = "FeatSpeedy";

        // same effect as the Mobile feat after a Dash: difficult terrain doesn't cost extra movement this turn
        var conditionAfterDash = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionFreedomOfMovement, $"Condition{NAME}AfterDash")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .SetParentCondition(ConditionDefinitions.ConditionFreedomOfMovement)
            .SetPossessive()
            .SetFeatures()
            .AddToDB();

        var movementAffinity = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinity{NAME}")
            .SetGuiPresentationNoContent(true)
            .SetBaseSpeedAdditiveModifier(2)
            .AddCustomSubFeatures(new ActionFinishedByMeSpeedy(conditionAfterDash))
            .AddToDB();

        var featureAgileMovement = FeatureDefinitionBuilder
            .Create($"Feature{NAME}AgileMovement")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new PhysicalAttackInitiatedOnMeSpeedy())
            .AddToDB();

        BuildAbilityGroup(
            feats, "Speedy", ["Dex", "Con"], _ => [movementAffinity, featureAgileMovement], 13);
    }

    private sealed class ActionFinishedByMeSpeedy(ConditionDefinition conditionAfterDash) : IActionFinishedByMe
    {
        public IEnumerator OnActionFinishedByMe(CharacterAction action)
        {
            if (action is not CharacterActionDash)
            {
                yield break;
            }

            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;

            rulesetCharacter.InflictCondition(
                conditionAfterDash.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                conditionAfterDash.Name,
                0,
                0,
                0);
        }
    }

    // Opportunity Attacks have Disadvantage against you
    private sealed class PhysicalAttackInitiatedOnMeSpeedy : IPhysicalAttackInitiatedOnMe
    {
        private static readonly TrendInfo Trend =
            new(-1, FeatureSourceType.Feat, "FeatureFeatSpeedyAgileMovement", null);

        public IEnumerator OnPhysicalAttackInitiatedOnMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier attackModifier,
            RulesetAttackMode attackMode)
        {
            if (action.ActionId == Id.AttackOpportunity)
            {
                attackModifier.AttackAdvantageTrends.Add(Trend);
            }

            yield break;
        }
    }

    #endregion

    #region Unarmed Fighting and Thrown Weapon Fighting

    private static void BuildUnarmedFighting(List<FeatDefinition> feats)
    {
        const string NAME = "UnarmedFighting";

        var featureUnarmedFighting = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentation(NAME, Category.FightingStyle)
            .AddCustomSubFeatures(
                new Behaviors.UpgradeWeaponDice(
                    (_, d) => (Math.Max(1, d.DiceNumber), DieType.D6, DieType.D6),
                    (a, _, _) => a?.SourceDefinition == ItemDefinitions.UnarmedStrikeBase),
                new Behaviors.UpgradeWeaponDice(
                    (_, d) => (Math.Max(1, d.DiceNumber), DieType.D8, DieType.D8),
                    (a, _, c) =>
                        a?.SourceDefinition == ItemDefinitions.UnarmedStrikeBase &&
                        ValidatorsCharacter.HasFreeHandBoth(c)))
            .AddToDB();

        var feat = FeatDefinitionWithPrerequisitesBuilder
            .Create($"Feat{NAME}")
            .SetGuiPresentation(NAME, Category.FightingStyle)
            .SetFeatures(featureUnarmedFighting)
            .SetFeatFamily(GroupFeats.FightingStyle)
            .AddToDB();

        feats.Add(feat);
        GroupFeats.FeatGroupFightingStyle.AddFeats(feat);
        Feats2024Set.Add(feat);
    }

    private static void BuildThrownWeaponFighting(List<FeatDefinition> feats)
    {
        const string NAME = "ThrownWeaponFighting";

        var featureThrownWeaponFighting = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentation(NAME, Category.FightingStyle)
            .AddCustomSubFeatures(new ModifyWeaponAttackModeThrownWeaponFighting())
            .AddToDB();

        var feat = FeatDefinitionWithPrerequisitesBuilder
            .Create($"Feat{NAME}")
            .SetGuiPresentation(NAME, Category.FightingStyle)
            .SetFeatures(featureThrownWeaponFighting)
            .SetFeatFamily(GroupFeats.FightingStyle)
            .AddToDB();

        feats.Add(feat);
        GroupFeats.FeatGroupFightingStyle.AddFeats(feat);
        Feats2024Set.Add(feat);
    }

    private sealed class ModifyWeaponAttackModeThrownWeaponFighting : IModifyWeaponAttackMode
    {
        private static readonly TrendInfo Trend =
            new(2, FeatureSourceType.CharacterFeature, "FeatureThrownWeaponFighting", null);

        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem weapon,
            bool canAddAbilityDamageBonus)
        {
            if (attackMode is not { thrown: true, ranged: true })
            {
                return;
            }

            var damage = attackMode.EffectDescription.FindFirstDamageForm();

            if (damage == null)
            {
                return;
            }

            damage.BonusDamage += 2;
            damage.DamageBonusTrends.Add(Trend);
        }
    }

    #endregion
}
