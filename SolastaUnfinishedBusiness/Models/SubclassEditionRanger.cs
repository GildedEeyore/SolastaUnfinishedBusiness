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
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Subclasses;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Ranger subclass features that need their own behavior (Gloom Stalker and Hunter)
internal static class SubclassEditionRanger
{
    private const string GloomName = "RangerGloomStalker";
    private const int MassFearRadiusInCells = 2; // 10 feet
    private const int SuddenStrikeRangeInCells = 1; // 5 feet
    private const int SuperiorHuntersPreyRangeInCells = 6; // 30 feet
    private const string DreadfulStrikeUsedKey = "DreadfulStrikeUsedThisTurn";
    private const string SuddenStrikePendingKey = "DreadfulStrikeSuddenStrikePending";

    private static FeatureDefinitionPower _powerDreadfulStrike;
    private static FeatureDefinitionPower _powerMassFearBurst;

    //
    // Gloom Stalker: Dread Ambusher (Ambusher's Leap and Initiative Bonus; Dreadful Strike is a separate power)
    //

    internal static FeatureDefinition BuildDreadAmbusher()
    {
        return FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifier{GloomName}DreadAmbusher2024")
            .SetGuiPresentation(Category.Feature)
            .SetModifierAbilityScore(AttributeDefinitions.Initiative, AttributeDefinitions.Wisdom)
            .AddCustomSubFeatures(new BattleStartedAmbushersLeap())
            .AddToDB();
    }

    private sealed class BattleStartedAmbushersLeap : ICharacterBattleStartedListener
    {
        public void OnCharacterBattleStarted(GameLocationCharacter locationCharacter, bool surprise)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;
            var condition = RangerGloomStalker.ConditionDreadAmbusherSpeed;

            rulesetCharacter.InflictCondition(
                condition.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                condition.Name,
                0,
                0,
                0);
        }
    }

    //
    // Gloom Stalker: Dreadful Strike. 2d6 Psychic once per turn, Wisdom modifier uses per Long Rest.
    // Stalker's Flurry (level 11) turns it into 2d8 and adds the Sudden Strike and Mass Fear options
    //

    private static EffectDescription DreadfulStrikeEffect(DieType die)
    {
        return EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Instantaneous)
            .SetTargetingData(Side.Enemy, RangeType.MeleeHit, 1, TargetType.IndividualsUnique)
            .SetEffectForms(
                EffectFormBuilder
                    .Create()
                    .SetDamageForm(DamageTypePsychic, 2, die)
                    .Build())
            .Build();
    }

    internal static FeatureDefinitionPower BuildDreadfulStrike()
    {
        _powerDreadfulStrike = FeatureDefinitionPowerBuilder
            .Create($"Power{GloomName}DreadfulStrike")
            .SetGuiPresentation(Category.Feature)
            .SetUsesAbilityBonus(ActivationTime.OnAttackHitAuto, RechargeRate.LongRest, AttributeDefinitions.Wisdom)
            .SetEffectDescription(DreadfulStrikeEffect(DieType.D6))
            .AddCustomSubFeatures(
                ValidatorsRestrictedContext.IsWeaponOrUnarmedAttack,
                ForcePowerUseInSpendPowerAction.Marker,
                new ValidatorsValidatePowerUse(character =>
                    GameLocationCharacter.GetFromActor(character) is not { } location ||
                    location.OncePerTurnIsValid(DreadfulStrikeUsedKey)),
                new ModifyEffectDescriptionStalkersFlurryDice(),
                new PowerOrSpellFinishedByMeDreadfulStrike(false, false))
            .AddToDB();

        return _powerDreadfulStrike;
    }

    private sealed class ModifyEffectDescriptionStalkersFlurryDice : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            var hero = character?.GetOriginalHero() ?? character;

            return SubclassEditionContext.Uses2024 &&
                   definition.Name == $"Power{GloomName}DreadfulStrike" &&
                   hero != null &&
                   hero.GetClassLevel(CharacterClassDefinitions.Ranger) >= 11;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            foreach (var form in effectDescription.EffectForms.Where(x =>
                         x.FormType == EffectForm.EffectFormType.Damage))
            {
                form.DamageForm.dieType = DieType.D8;
            }

            return effectDescription;
        }
    }

    // records that Dreadful Strike was used this turn and queues the extra effect picked at level 11
    private sealed class PowerOrSpellFinishedByMeDreadfulStrike(bool suddenStrike, bool massFear)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var attacker = action.ActingCharacter;

            attacker.SetSpecialFeatureUses(DreadfulStrikeUsedKey, 1);

            var target = action.ActionParams.TargetCharacters.FirstOrDefault();

            if (target == null)
            {
                yield break;
            }

            if (suddenStrike)
            {
                attacker.SetSpecialFeatureUses(SuddenStrikePendingKey, 1);
            }

            if (!massFear)
            {
                yield break;
            }

            var battle = Gui.Battle;

            if (battle == null)
            {
                yield break;
            }

            // the target and each creature within 10 feet of it
            var targets = battle.AllContenders
                .Where(x =>
                    x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                    x.IsOppositeSide(attacker.Side) &&
                    (x == target || DistanceCalculation.GetDistanceFromCharacters(target, x) <= MassFearRadiusInCells))
                .ToArray();

            if (targets.Length == 0)
            {
                yield break;
            }

            attacker.MyExecuteActionPowerNoCost(
                PowerProvider.Get(_powerMassFearBurst, attacker.RulesetCharacter), targets);
        }
    }

    // level 11: Sudden Strike and Mass Fear share the Dreadful Strike uses
    internal static FeatureDefinition BuildStalkersFlurry()
    {
        var powerSuddenStrike = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{GloomName}DreadfulStrikeSuddenStrike")
            .SetGuiPresentation(Category.Feature)
            .SetSharedPool(ActivationTime.OnAttackHitAuto, _powerDreadfulStrike)
            .SetEffectDescription(DreadfulStrikeEffect(DieType.D8))
            .AddCustomSubFeatures(
                ValidatorsRestrictedContext.IsWeaponOrUnarmedAttack,
                ForcePowerUseInSpendPowerAction.Marker,
                new ValidatorsValidatePowerUse(character =>
                    GameLocationCharacter.GetFromActor(character) is not { } location ||
                    location.OncePerTurnIsValid(DreadfulStrikeUsedKey)),
                new PowerOrSpellFinishedByMeDreadfulStrike(true, false))
            .AddToDB();

        var powerMassFear = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{GloomName}DreadfulStrikeMassFear")
            .SetGuiPresentation(Category.Feature)
            .SetSharedPool(ActivationTime.OnAttackHitAuto, _powerDreadfulStrike)
            .SetEffectDescription(DreadfulStrikeEffect(DieType.D8))
            .AddCustomSubFeatures(
                ValidatorsRestrictedContext.IsWeaponOrUnarmedAttack,
                ForcePowerUseInSpendPowerAction.Marker,
                new ValidatorsValidatePowerUse(character =>
                    GameLocationCharacter.GetFromActor(character) is not { } location ||
                    location.OncePerTurnIsValid(DreadfulStrikeUsedKey)),
                new PowerOrSpellFinishedByMeDreadfulStrike(false, true))
            .AddToDB();

        // not granted: executed by Mass Fear on the creatures around the target
        _powerMassFearBurst = FeatureDefinitionPowerBuilder
            .Create($"Power{GloomName}MassFearBurst")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 24, TargetType.IndividualsUnique, 20)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(ConditionDefinitions.ConditionFrightened,
                                ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .Build())
            .AddToDB();

        var feature = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{GloomName}StalkersFlurry2024")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerSuddenStrike, powerMassFear)
            .AddToDB();

        // Sudden Strike: another attack with the same weapon against a different creature within 5 feet of the target
        feature.AddCustomSubFeatures(new PhysicalAttackFinishedByMeSuddenStrike());

        return feature;
    }

    private sealed class PhysicalAttackFinishedByMeSuddenStrike : IPhysicalAttackFinishedByMe
    {
        public IEnumerator OnPhysicalAttackFinishedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            if (attacker.GetSpecialFeatureUses(SuddenStrikePendingKey, 0) != 1)
            {
                yield break;
            }

            attacker.SetSpecialFeatureUses(SuddenStrikePendingKey, 0);

            if (attackMode == null || battleManager.Battle == null)
            {
                yield break;
            }

            var other = battleManager.Battle.AllContenders
                .Where(x =>
                    x != defender &&
                    x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                    x.IsOppositeSide(attacker.Side) &&
                    attacker.CanPerceiveTarget(x) &&
                    DistanceCalculation.GetDistanceFromCharacters(defender, x) <= SuddenStrikeRangeInCells &&
                    attacker.IsWithinRange(x, attackMode.reachRange))
                .OrderBy(x => x.RulesetCharacter.CurrentHitPoints)
                .FirstOrDefault();

            if (other == null)
            {
                yield break;
            }

            var attackModeCopy = RulesetAttackMode.AttackModesPool.Get();

            attackModeCopy.Copy(attackMode);

            var actionModifier = new ActionModifier
            {
                proximity = attacker.IsWithinRange(other, 1) ? AttackProximity.Melee : AttackProximity.Range
            };

            attacker.MyExecuteActionAttack(ActionDefinitions.Id.AttackFree, other, attackModeCopy, actionModifier);
        }
    }

    //
    // Gloom Stalker: Umbral Sight (Darkvision 60 feet, +60 feet when you already have it)
    //

    internal static FeatureDefinition BuildUmbralSight()
    {
        var senseDarkvision24 = FeatureDefinitionSenseBuilder
            .Create(FeatureDefinitionSenses.SenseDarkvision, "SenseDarkvision24")
            .SetGuiPresentationNoContent(true)
            .SetSense(SenseMode.Type.Darkvision, 24, 12)
            .AddToDB();

        return FeatureDefinitionBuilder
            .Create($"Feature{GloomName}UmbralSight2024")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new RangerGloomStalker.CustomBehaviorUmbralSight(senseDarkvision24, true))
            .AddToDB();
    }

    //
    // Gloom Stalker: Iron Mind (Wisdom saving throw proficiency; a character that already has it chooses Intelligence
    // or Charisma instead). The choice only lists the proficiencies the character doesn't have yet, and the game
    // can't hide the Intelligence and Charisma options from a character without Wisdom proficiency
    //

    internal static FeatureDefinition BuildIronMind()
    {
        var options = new[]
            {
                AttributeDefinitions.Wisdom, AttributeDefinitions.Intelligence, AttributeDefinitions.Charisma
            }
            .Select(x => (FeatureDefinition)FeatureDefinitionProficiencyBuilder
                .Create($"Proficiency{GloomName}IronMind2024{x}")
                .SetGuiPresentation($"Proficiency{GloomName}IronMind2024{x}", Category.Feature)
                .SetProficiencies(ProficiencyType.SavingThrow, x)
                .AddToDB())
            .ToArray();

        var featureSet = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{GloomName}IronMind2024")
            .SetGuiPresentation($"Proficiency{GloomName}IronMind2024", Category.Feature)
            .SetMode(FeatureDefinitionFeatureSet.FeatureSetMode.Exclusion)
            .AddFeatureSet(options)
            .AddToDB();

        featureSet.uniqueChoices = true;

        return featureSet;
    }

    //
    // Gloom Stalker: Shadowy Dodge (Reaction: Disadvantage on the attack roll, then teleport up to 30 feet)
    //

    internal static FeatureDefinition BuildShadowyDodge()
    {
        var powerTeleport = FeatureDefinitionPowerBuilder
            .Create($"Power{GloomName}ShadowyDodgeTeleport")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.MistyStep)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(EffectDescriptionBuilder.Create(SpellDefinitions.MistyStep).Build())
            .AddToDB();

        var feature = FeatureDefinitionBuilder
            .Create($"Feature{GloomName}ShadowyDodge2024")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new RangerGloomStalker.TryAlterOutcomeAttackShadowyDodge(feature, powerTeleport));

        return feature;
    }

    //
    // Hunter: Hunter's Lore. When Hunter's Mark is cast on a creature its Immunities, Resistances and
    // Vulnerabilities are revealed in the log
    //

    internal static FeatureDefinition BuildHuntersLore()
    {
        var feature = FeatureDefinitionBuilder
            .Create("FeatureRangerHunterHuntersLore2024")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new MagicEffectFinishedByMeHuntersLore(feature));

        return feature;
    }

    private sealed class MagicEffectFinishedByMeHuntersLore(FeatureDefinition feature) : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action is not CharacterActionCastSpell { ActiveSpell.SpellDefinition.Name: "HuntersMark" })
            {
                yield break;
            }

            foreach (var target in targets.Where(x => x.RulesetCharacter != null))
            {
                LogAffinities(attacker, target, feature);
            }
        }
    }

    // writes the Immunities, Resistances and Vulnerabilities of the target in the log
    internal static void LogAffinities(GameLocationCharacter attacker, GameLocationCharacter target, FeatureDefinition feature)
    {
        var features = new List<FeatureDefinition>();

        target.RulesetCharacter.EnumerateFeaturesToBrowse<FeatureDefinitionDamageAffinity>(features);

        string Describe(DamageAffinityType type)
        {
            var types = features
                .OfType<FeatureDefinitionDamageAffinity>()
                .Where(x => x.DamageAffinityType == type)
                .Select(x => x.DamageType)
                .Distinct()
                .ToList();

            return types.Count == 0
                ? "-"
                : string.Join(", ", types.Select(x => x.Replace("Damage", string.Empty)));
        }

        attacker.RulesetCharacter.LogCharacterUsedFeature(
            feature,
            "Feedback/&HuntersLoreLine",
            false,
            (ConsoleStyleDuplet.ParameterType.Base, target.Name),
            (ConsoleStyleDuplet.ParameterType.Base, Describe(DamageAffinityType.Immunity)),
            (ConsoleStyleDuplet.ParameterType.Base, Describe(DamageAffinityType.Resistance)),
            (ConsoleStyleDuplet.ParameterType.Base, Describe(DamageAffinityType.Vulnerability)));
    }

    //
    // Hunter: Hunter's Prey (Colossus Slayer or Horde Breaker) and Defensive Tactics (Escape the Horde or
    // Multiattack Defense): the 2014 third options are removed
    //

    internal static FeatureDefinition BuildOptionSetWithout(
        FeatureDefinitionFeatureSet original, string name, string optionToRemove)
    {
        var copy = FeatureDefinitionFeatureSetBuilder
            .Create(original, name)
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        copy.FeatureSet.RemoveAll(x => Contains(x, optionToRemove));

        return copy;
    }

    private static bool Contains(FeatureDefinition feature, string name)
    {
        if (feature.Name.Contains(name))
        {
            return true;
        }

        return feature is FeatureDefinitionFeatureSet set && set.FeatureSet.Any(x => Contains(x, name));
    }

    //
    // Hunter: Superior Hunter's Prey. Once per turn when you deal damage to a creature marked by your Hunter's
    // Mark, the spell's extra damage is also dealt to a different creature within 30 feet of the first
    //

    internal static FeatureDefinition BuildSuperiorHuntersPrey()
    {
        var power = FeatureDefinitionPowerBuilder
            .Create("PowerRangerHunterSuperiorHuntersPreyStrike")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Instantaneous)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypeForce, 1, DieType.D6)
                            .Build())
                    .Build())
            .AddToDB();

        var feature = FeatureDefinitionBuilder
            .Create("FeatureRangerHunterSuperiorHuntersPrey2024")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new PhysicalAttackFinishedByMeSuperiorHuntersPrey(feature, power));

        return feature;
    }

    private sealed class PhysicalAttackFinishedByMeSuperiorHuntersPrey(
        FeatureDefinition feature,
        FeatureDefinitionPower power) : IPhysicalAttackFinishedByMe
    {
        public IEnumerator OnPhysicalAttackFinishedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                damageAmount <= 0 ||
                battleManager.Battle == null ||
                !attacker.OncePerTurnIsValid(feature.Name) ||
                defender.RulesetCharacter is not { } rulesetDefender ||
                !rulesetDefender.AllConditions.Any(x =>
                    x.ConditionDefinition.Name == "ConditionHuntersMark" && x.SourceGuid == attacker.Guid))
            {
                yield break;
            }

            var other = battleManager.Battle.AllContenders
                .Where(x =>
                    x != defender &&
                    x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                    x.IsOppositeSide(attacker.Side) &&
                    attacker.CanPerceiveTarget(x) &&
                    DistanceCalculation.GetDistanceFromCharacters(defender, x) <= SuperiorHuntersPreyRangeInCells)
                .OrderBy(x => DistanceCalculation.GetDistanceFromCharacters(defender, x))
                .FirstOrDefault();

            if (other == null)
            {
                yield break;
            }

            attacker.SetSpecialFeatureUses(feature.Name, 1);
            attacker.RulesetCharacter.LogCharacterUsedFeature(feature);
            attacker.MyExecuteActionPowerNoCost(PowerProvider.Get(power, attacker.RulesetCharacter), other);
        }
    }

    //
    // Hunter: Superior Hunter's Defense. Reaction when you take damage: Resistance to that damage type
    // (and any other damage of the same type) until the end of the turn
    //

    private static readonly string[] DamageTypes =
    [
        DamageTypeAcid, DamageTypeBludgeoning, DamageTypeCold, DamageTypeFire, DamageTypeForce, DamageTypeLightning,
        DamageTypeNecrotic, DamageTypePiercing, DamageTypePoison, DamageTypePsychic, DamageTypeRadiant,
        DamageTypeSlashing, DamageTypeThunder
    ];

    internal static FeatureDefinition BuildSuperiorHuntersDefense()
    {
        var db = DatabaseRepository.GetDatabase<FeatureDefinitionDamageAffinity>();
        var conditions = new Dictionary<string, ConditionDefinition>();

        foreach (var damageType in DamageTypes)
        {
            var shortName = damageType.Replace("Damage", string.Empty);
            var affinity = new[]
                {
                    $"DamageAffinity{shortName}Resistance", $"DamageAffinity{shortName}ResistanceTrue",
                    $"DamageAffinity{shortName}DamageResistance"
                }
                .Select(x => db.TryGetElement(x, out var found) ? found : null)
                .FirstOrDefault(x => x);

            if (!affinity)
            {
                Main.Error($"SubclassEditionRanger: no resistance feature found for {damageType}.");

                continue;
            }

            conditions.Add(
                damageType,
                ConditionDefinitionBuilder
                    .Create($"ConditionRangerHunterSuperiorHuntersDefense{shortName}")
                    .SetGuiPresentation("FeatureRangerHunterSuperiorHuntersDefense2024", Category.Feature,
                        ConditionDefinitions.ConditionShielded)
                    .SetPossessive()
                    .SetFeatures(affinity)
                    // until the end of the current turn
                    .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
                    .AddToDB());
        }

        var feature = FeatureDefinitionBuilder
            .Create("FeatureRangerHunterSuperiorHuntersDefense2024")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var behavior = new SuperiorHuntersDefenseBehavior(feature, conditions);

        feature.AddCustomSubFeatures(behavior);

        return feature;
    }

    private sealed class SuperiorHuntersDefenseBehavior(
        FeatureDefinition feature,
        Dictionary<string, ConditionDefinition> conditions)
        : IPhysicalAttackBeforeHitConfirmedOnMe, IMagicEffectBeforeHitConfirmedOnMe
    {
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
            return React(battleManager, attacker, defender, actualEffectForms);
        }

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
            return React(battleManager, attacker, defender, actualEffectForms);
        }

        private IEnumerator React(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            List<EffectForm> actualEffectForms)
        {
            var rulesetDefender = defender.RulesetCharacter;

            if (rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } || !defender.CanReact())
            {
                yield break;
            }

            var types = actualEffectForms
                .Where(x => x.FormType == EffectForm.EffectFormType.Damage)
                .Select(x => x.DamageForm.DamageType)
                .Distinct()
                .Where(x => conditions.ContainsKey(x) &&
                            !rulesetDefender.HasAnyConditionOfType(conditions[x].Name))
                .ToList();

            if (types.Count == 0)
            {
                yield break;
            }

            yield return defender.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                "SuperiorHuntersDefense",
                "CustomReactionSuperiorHuntersDefenseDescription".Localized(Category.Reaction),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                rulesetDefender.LogCharacterUsedFeature(feature);

                foreach (var condition in types.Select(x => conditions[x]))
                {
                    rulesetDefender.InflictCondition(
                        condition.Name,
                        DurationType.Round,
                        0,
                        TurnOccurenceType.EndOfTurn,
                        AttributeDefinitions.TagEffect,
                        rulesetDefender.guid,
                        rulesetDefender.CurrentFaction.Name,
                        1,
                        condition.Name,
                        0,
                        0,
                        0);
                }
            }
        }
    }
}
