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
using static ActionDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Subclasses;

// The 2024 Arcane Archer (Arcana Unleashed). It reuses the Arcane Shot toggle, power bundle and selection pool of the
// 2014 subclass, with its own power (uses = Intelligence modifier, short rest), options and behavior.
//
// Built: Arcane Shot options Banishing, Beguiling, Bursting, Enfeebling, Grasping and Shadow; Curving Shot;
// Ever-Ready Shot; Masterful Shots.
// Not built (see the report): Piercing Shot and Seeking Shot (they replace the attack roll with a save and the weapon
// damage), Magical Ammunition (fires at a solid surface and attaches), Indomitable Teleport (the outcome of the
// Indomitable reroll is not exposed to a hook).
internal static class MartialArcaneArcher2024
{
    private const string Name = "MartialArcaneArcher";
    private const string FeatureSetName = $"FeatureSet{Name}ArcaneShot2024";
    private const string ArcaneShotMarker = "ArcaneShot2024";
    private const Id ArcaneArcherToggle2024 = (Id)ExtraActionId.ArcaneArcherToggle2024;

    private enum Shot
    {
        Banishing,
        Beguiling,
        Bursting,
        Enfeebling,
        Grasping,
        Shadow
    }

    private static readonly Dictionary<FeatureDefinitionPower, (Shot shot, IMagicEffect visual)> Options = [];

    private static FeatureDefinitionPower _powerArcaneShot;
    private static ConditionDefinition _conditionEnfeebled;
    private static ConditionDefinition _conditionGrasped;

    internal static FeatureDefinitionPower PowerArcaneShot2024 => _powerArcaneShot;

    // builds every 2024 feature and returns the unlocks of the 2024 version
    internal static List<FeatureUnlockByLevel> Build()
    {
        // Arcane Shot (level 3): uses equal to your Intelligence modifier (minimum 1)

        _powerArcaneShot = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ArcaneShot2024")
            .SetGuiPresentation(FeatureSetName, Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.ShortRest, 1, 0)
            .DelegatedToAction()
            .AddToDB();

        _powerArcaneShot.AddCustomSubFeatures(
            HasModifiedUses.Marker,
            new IntelligenceUses(_powerArcaneShot));

        _conditionEnfeebled = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionPoisoned, $"Condition{Name}EnfeeblingShot2024")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .SetParentCondition(ConditionDefinitions.ConditionPoisoned)
            .AddFeatures(
                FeatureDefinitionBuilder
                    .Create($"Feature{Name}EnfeeblingShot2024Reduction")
                    .SetGuiPresentationNoContent(true)
                    .AddCustomSubFeatures(new PhysicalAttackBeforeHitConfirmedOnEnemyEnfeeblingShot())
                    .AddToDB())
            .AddToDB();

        _conditionGrasped = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionRestrained, $"Condition{Name}GraspingShot2024")
            .SetParentCondition(ConditionDefinitions.ConditionRestrained)
            .SetFeatures()
            .SetConditionParticleReference(ConditionDefinitions.ConditionRestrainedByMagicalArrow)
            .AddToDB();

        var powers = new List<FeatureDefinitionPower>
        {
            BuildOption("Banishing", Shot.Banishing, Banishment),
            BuildOption("Beguiling", Shot.Beguiling, CharmPerson),
            BuildOption("Bursting", Shot.Bursting, FireBolt),
            BuildOption("Enfeebling", Shot.Enfeebling, RayOfEnfeeblement),
            BuildOption("Grasping", Shot.Grasping, Entangle),
            BuildOption("Shadow", Shot.Shadow, Blindness)
        };

        _powerArcaneShot.AddCustomSubFeatures(new CustomBehaviorArcaneShot());

        PowerBundle.RegisterPowerBundle(_powerArcaneShot, false, powers.ToArray());

        _ = ActionDefinitionBuilder
            .Create(MetamagicToggle, "ArcaneArcherToggle2024")
            .SetOrUpdateGuiPresentation(FeatureSetName, Category.Feature)
            .RequiresAuthorization()
            .SetActionId(ExtraActionId.ArcaneArcherToggle2024)
            .SetActivatedPower(_powerArcaneShot)
            .OverrideClassName("Toggle")
            .AddToDB();

        var actionAffinityToggle = FeatureDefinitionActionAffinityBuilder
            .Create(FeatureDefinitionActionAffinitys.ActionAffinitySorcererMetamagicToggle,
                "ActionAffinityArcaneArcherToggle2024")
            .SetGuiPresentationNoContent(true)
            .SetAuthorizedActions(ArcaneArcherToggle2024)
            .AddToDB();

        // learn two options at level 3, and one more (replacing one you know, if you wish) at 7, 10, 15 and 18

        var unlearn = CustomInvocationPoolDefinitionBuilder
            .Create("InvocationPoolArcaneShotUnlearn2024")
            .SetGuiPresentation(Category.Feature)
            .Setup(InvocationPoolTypeCustom.Pools.ArcaneShotChoice, 1, true)
            .AddToDB();

        var featureSetArcaneShot = FeatureDefinitionFeatureSetBuilder
            .Create(FeatureSetName)
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                actionAffinityToggle,
                MartialArcaneArcher.InvocationPoolArcaneShotChoice2,
                _powerArcaneShot)
            .AddToDB();

        // Curving Shot (level 7)

        var featureCurvingShot = FeatureDefinitionBuilder
            .Create($"Feature{Name}CurvingShot")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new PhysicalAttackFinishedByMeCurvingShot())
            .AddToDB();

        // Ever-Ready Shot (level 10)

        var featureEverReadyShot = FeatureDefinitionBuilder
            .Create($"Feature{Name}EverReadyShot2024")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureEverReadyShot.AddCustomSubFeatures(new BattleStartedListenerEverReadyShot(featureEverReadyShot));

        // Masterful Shots (level 18)

        var featureMasterfulShots = FeatureDefinitionBuilder
            .Create($"Feature{Name}MasterfulShots")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new PhysicalAttackFinishedOnMeMasterfulShots())
            .AddToDB();

        var pool1 = MartialArcaneArcher.InvocationPoolArcaneShotChoice1;

        return
        [
            new FeatureUnlockByLevel(featureSetArcaneShot, 3),
            new FeatureUnlockByLevel(featureCurvingShot, 7),
            new FeatureUnlockByLevel(pool1, 7),
            new FeatureUnlockByLevel(unlearn, 7),
            new FeatureUnlockByLevel(featureEverReadyShot, 10),
            new FeatureUnlockByLevel(pool1, 10),
            new FeatureUnlockByLevel(unlearn, 10),
            new FeatureUnlockByLevel(pool1, 15),
            new FeatureUnlockByLevel(unlearn, 15),
            new FeatureUnlockByLevel(featureMasterfulShots, 18),
            new FeatureUnlockByLevel(pool1, 18),
            new FeatureUnlockByLevel(unlearn, 18)
        ];
    }

    private static FeatureDefinitionPower BuildOption(string key, Shot shot, SpellDefinition visual)
    {
        var power = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}{key}Shot2024")
            .SetGuiPresentation(Category.Feature, visual, hidden: true)
            .SetSharedPool(ActivationTime.NoCost, _powerArcaneShot)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 1, TargetType.Individuals)
                    .Build())
            .AddCustomSubFeatures(ClassHolder.Fighter)
            .AddToDB();

        Options.Add(power, (shot, visual));

        var guiPresentation = power.guiPresentation;

        _ = CustomInvocationDefinitionBuilder
            .Create($"CustomInvocation{Name}{key}Shot2024")
            .SetGuiPresentation(title: guiPresentation.Title, description: guiPresentation.Description,
                sprite: guiPresentation.SpriteReference)
            .SetPoolType(InvocationPoolTypeCustom.Pools.ArcaneShotChoice)
            .SetGrantedFeature(power)
            .AddCustomSubFeatures(ModifyInvocationVisibility.Marker)
            .AddValidators(Is2024Option)
            .AddToDB();

        return power;
    }

    private static bool Is2024Option(RulesetCharacter character, BaseDefinition definition, out string requirement)
    {
        requirement = null;

        return MartialArcaneArcher.IsArcaneArcher2024(character);
    }

    // the Arcane Shot Die: d6, d8 at level 10, d10 at level 15 and d12 at level 18
    private static DieType GetDieType(RulesetCharacter character)
    {
        return character.GetClassLevel(CharacterClassDefinitions.Fighter) switch
        {
            >= 18 => DieType.D12,
            >= 15 => DieType.D10,
            >= 10 => DieType.D8,
            _ => DieType.D6
        };
    }

    private static int RollShotDice(RulesetCharacter character, int count, string title)
    {
        var dieType = GetDieType(character);
        var total = 0;

        for (var i = 0; i < count; i++)
        {
            var roll = RollDie(dieType, AdvantageType.None, out _, out _);

            character.ShowDieRoll(dieType, roll, title: title);
            total += roll;
        }

        return total;
    }

    private static int GetIntModifier(RulesetCharacter character)
    {
        return AttributeDefinitions.ComputeAbilityScoreModifier(
            character.TryGetAttributeValue(AttributeDefinitions.Intelligence));
    }

    private static void AddCondition(
        RulesetActor target,
        ConditionDefinition condition,
        RulesetCharacter source,
        DurationType durationType,
        int duration,
        TurnOccurenceType occurence)
    {
        target.AddConditionOfCategory(
            AttributeDefinitions.TagEffect,
            RulesetCondition.CreateActiveCondition(
                target.Guid,
                condition,
                durationType,
                duration,
                occurence,
                source.Guid,
                source.CurrentFaction.Name));
    }

    //
    // Arcane Shot uses: Intelligence modifier (minimum 1). The power has 1 use, so this adds the rest
    //

    private sealed class IntelligenceUses(FeatureDefinitionPower pool) : IModifyPowerPoolAmount
    {
        public FeatureDefinitionPower PowerPool => pool;

        public int PoolChangeAmount(RulesetCharacter character)
        {
            return System.Math.Max(0, GetIntModifier(character) - 1);
        }
    }

    //
    // Arcane Shot: once per turn, when you hit with a ranged weapon with the Ammunition property
    //

    private sealed class CustomBehaviorArcaneShot : IPhysicalAttackBeforeHitConfirmedOnEnemy, IPhysicalAttackFinishedByMe
    {
        private FeatureDefinitionPower _selectedPower;

        public IEnumerator OnPhysicalAttackBeforeHitConfirmedOnEnemy(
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
            _selectedPower = null;

            var rulesetAttacker = attacker.RulesetCharacter;
            var usablePower = PowerProvider.Get(PowerArcaneShot2024, rulesetAttacker);

            if (!attacker.OnceInMyTurnIsValid(ArcaneShotMarker) ||
                !rulesetAttacker.IsToggleEnabled(ArcaneArcherToggle2024) ||
                !MartialArcaneArcher.IsBow(attackMode, null, null) ||
                rulesetAttacker.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            yield return attacker.MyReactToSpendPowerBundle(
                usablePower,
                [defender],
                attacker,
                "ArcaneShot",
                reactionValidated: ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated(ReactionRequestSpendBundlePower reactionRequest)
            {
                attacker.SetSpecialFeatureUses(ArcaneShotMarker, 0);

                var subPowers = PowerArcaneShot2024.GetBundle()?.SubPowers;

                if (subPowers == null)
                {
                    return;
                }

                _selectedPower = subPowers[reactionRequest.SelectedSubOption];

                EffectHelpers.StartVisualEffect(
                    attacker, defender, Options[_selectedPower].visual, EffectHelpers.EffectType.Effect);
            }
        }

        public IEnumerator OnPhysicalAttackFinishedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            var selectedPower = _selectedPower;

            _selectedPower = null;

            if (selectedPower == null ||
                rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                !Options.TryGetValue(selectedPower, out var option))
            {
                yield break;
            }

            Apply(attacker, defender, option.shot, selectedPower, rollOutcome == RollOutcome.CriticalSuccess);
        }

        private static void Apply(
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            Shot shot,
            FeatureDefinitionPower power,
            bool critical)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var title = power.GuiPresentation.Title;
            var saveDc = 8 + rulesetAttacker.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus) +
                         GetIntModifier(rulesetAttacker);
            var multiplier = critical ? 2 : 1;

            // extra damage equal to some rolls of the Arcane Shot Die
            void Damage(GameLocationCharacter target, int dice, string damageType)
            {
                var amount = RollShotDice(rulesetAttacker, dice * multiplier, title);

                PsionDisciplines.InflictDamage(attacker, target, amount, damageType);
            }

            bool Failed(string ability, string damageType)
            {
                if (defender.RulesetActor is not { IsDeadOrDyingOrUnconscious: false })
                {
                    return false;
                }

                var outcome = defender.RulesetActor.MakeSimpleSavingThrow(
                    ability, saveDc, power, damageType: damageType);

                return outcome is RollOutcome.Failure or RollOutcome.CriticalFailure;
            }

            switch (shot)
            {
                case Shot.Banishing:
                    // incapacitated with a Speed of 0 until the end of its next turn, when it reappears
                    Damage(defender, 1, DamageTypePsychic);

                    if (Failed(AttributeDefinitions.Charisma, DamageTypePsychic))
                    {
                        AddCondition(defender.RulesetActor, ConditionDefinitions.ConditionBanished, rulesetAttacker,
                            DurationType.Round, 1, TurnOccurenceType.EndOfTurn);
                    }

                    break;

                case Shot.Beguiling:
                    // charmed until the start of your next turn
                    Damage(defender, 2, DamageTypePsychic);

                    if (Failed(AttributeDefinitions.Wisdom, DamageTypePsychic))
                    {
                        AddCondition(defender.RulesetActor, ConditionDefinitions.ConditionCharmed, rulesetAttacker,
                            DurationType.Round, 1, (TurnOccurenceType)ExtraTurnOccurenceType.StartOfSourceTurn);
                    }

                    break;

                case Shot.Bursting:
                    // the target and each creature within 10 feet of it take the same damage
                    var burst = RollShotDice(rulesetAttacker, 2 * multiplier, title);

                    foreach (var target in Gui.Battle?.AllContenders
                                 .Where(x => x.RulesetActor is { IsDeadOrDyingOrUnconscious: false } &&
                                             x.IsWithinRange(defender, 2))
                                 .ToList() ?? [defender])
                    {
                        PsionDisciplines.InflictDamage(attacker, target, burst, DamageTypeForce);
                    }

                    break;

                case Shot.Enfeebling:
                    // poisoned until the end of its next turn, and it deals less damage with its hits
                    Damage(defender, 2, DamageTypeNecrotic);

                    if (Failed(AttributeDefinitions.Constitution, DamageTypeNecrotic))
                    {
                        AddCondition(defender.RulesetActor, _conditionEnfeebled, rulesetAttacker,
                            DurationType.Round, 1, TurnOccurenceType.EndOfTurn);
                    }

                    break;

                case Shot.Grasping:
                    // restrained for 1 minute
                    Damage(defender, 1, DamageTypeSlashing);

                    if (Failed(AttributeDefinitions.Strength, DamageTypeSlashing))
                    {
                        AddCondition(defender.RulesetActor, _conditionGrasped, rulesetAttacker,
                            DurationType.Minute, 1, TurnOccurenceType.EndOfTurn);
                    }

                    break;

                case Shot.Shadow:
                    // blinded until the end of its next turn
                    Damage(defender, 1, DamageTypePsychic);

                    if (Failed(AttributeDefinitions.Wisdom, DamageTypePsychic))
                    {
                        AddCondition(defender.RulesetActor, ConditionDefinitions.ConditionBlinded, rulesetAttacker,
                            DurationType.Round, 1, TurnOccurenceType.EndOfTurn);
                    }

                    break;
            }
        }
    }

    //
    // Enfeebling Shot: whenever the poisoned target hits with an attack roll, it subtracts one roll of your Arcane
    // Shot Die from the damage
    //

    private sealed class PhysicalAttackBeforeHitConfirmedOnEnemyEnfeeblingShot : IPhysicalAttackBeforeHitConfirmedOnEnemy
    {
        public IEnumerator OnPhysicalAttackBeforeHitConfirmedOnEnemy(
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
            var rulesetAttacker = attacker.RulesetCharacter;
            var damageForm = actualEffectForms.FirstOrDefault(x => x.FormType == EffectForm.EffectFormType.Damage);

            if (damageForm == null ||
                !rulesetAttacker.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, _conditionEnfeebled.Name, out var activeCondition) ||
                !RulesetEntity.TryGetEntity<RulesetCharacter>(activeCondition.SourceGuid, out var rulesetSource))
            {
                yield break;
            }

            damageForm.DamageForm.BonusDamage -= RollShotDice(
                rulesetSource, 1, _conditionEnfeebled.GuiPresentation.Title);
        }
    }

    //
    // Curving Shot: when a ranged attack with an Ammunition weapon misses, a Bonus Action sends the shot to another
    // creature you can see within the weapon's range and within 60 feet of the original target
    //

    private sealed class PhysicalAttackFinishedByMeCurvingShot : IPhysicalAttackFinishedByMe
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
            if (rollOutcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure) ||
                Gui.Battle == null ||
                attackMode == null ||
                !MartialArcaneArcher.IsBow(attackMode, null, null) ||
                attacker.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                attacker.GetActionTypeStatus(ActionType.Bonus) != ActionStatus.Available)
            {
                yield break;
            }

            var candidates = Gui.Battle.AllContenders
                .Where(x => x != defender &&
                            x.RulesetActor is { IsDeadOrDyingOrUnconscious: false } &&
                            x.IsOppositeSide(attacker.Side) &&
                            attacker.CanPerceiveTarget(x) &&
                            x.IsWithinRange(defender, 12) &&
                            attacker.IsWithinRange(x, attackMode.maxRange))
                .ToList();

            if (candidates.Count == 0)
            {
                yield break;
            }

            var choice = 0;
            var options = new List<(string label, bool available)>
            {
                (Gui.Localize("Reaction/&CustomReactionMartialArcaneArcherCurvingShotNone"), true)
            };

            options.AddRange(candidates.Select(x => (x.Name, true)));

            yield return attacker.MyReactToSelectOption(
                attacker,
                "MartialArcaneArcherCurvingShot",
                "CustomReactionMartialArcaneArcherCurvingShotText".Localized(Category.Reaction),
                options,
                option => choice = option,
                battleManager: battleManager);

            if (choice <= 0)
            {
                yield break;
            }

            attacker.SpendActionType(ActionType.Bonus);

            var attackModeCopy = RulesetAttackMode.AttackModesPool.Get();

            attackModeCopy.Copy(attackMode);

            attacker.MyExecuteActionAttack(
                Id.AttackFree,
                candidates[choice - 1],
                attackModeCopy,
                new ActionModifier { proximity = AttackProximity.Range });
        }
    }

    //
    // Ever-Ready Shot: when you roll Initiative, you regain one expended use of Arcane Shot
    //

    private sealed class BattleStartedListenerEverReadyShot(FeatureDefinition feature) : ICharacterBattleStartedListener
    {
        public void OnCharacterBattleStarted(GameLocationCharacter locationCharacter, bool surprise)
        {
            var character = locationCharacter.RulesetCharacter;

            if (character is not { IsDeadOrDyingOrUnconscious: false } ||
                character.GetClassLevel(CharacterClassDefinitions.Fighter) < 10)
            {
                return;
            }

            var usablePower = PowerProvider.Get(PowerArcaneShot2024, character);

            if (usablePower.RemainingUses >= usablePower.MaxUses)
            {
                return;
            }

            character.RepayPowerUse(usablePower);
            character.LogCharacterUsedFeature(feature);
        }
    }

    //
    // Masterful Shots: when a creature you can see misses you with an attack roll, a Reaction moves you up to half
    // your Speed away from it without provoking Opportunity Attacks, then you can make a ranged attack against it
    //

    private sealed class PhysicalAttackFinishedOnMeMasterfulShots : IPhysicalAttackFinishedOnMe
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
            if (rollOutcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure) ||
                !attacker.IsOppositeSide(defender.Side) ||
                !defender.CanReact() ||
                !defender.CanPerceiveTarget(attacker) ||
                defender.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } rulesetDefender ||
                rulesetDefender.GetSubclassLevel(CharacterClassDefinitions.Fighter, Name) < 18 ||
                attacker.RulesetActor is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            var rangedMode = defender.FindActionAttackMode(Id.AttackMain);

            if (rangedMode == null || !MartialArcaneArcher.IsBow(rangedMode, null, null))
            {
                yield break;
            }

            var validated = false;

            yield return defender.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                defender,
                "MartialArcaneArcherMasterfulShots",
                "CustomReactionMartialArcaneArcherMasterfulShotsText".Localized(Category.Reaction),
                () => validated = true,
                battleManager: battleManager);

            if (!validated)
            {
                yield break;
            }

            defender.SpendActionType(ActionType.Reaction);

            yield return ReactionMove.Move(defender, true);

            if (!defender.IsWithinRange(attacker, rangedMode.maxRange))
            {
                yield break;
            }

            var attackModeCopy = RulesetAttackMode.AttackModesPool.Get();

            attackModeCopy.Copy(rangedMode);

            defender.MyExecuteActionAttack(
                Id.AttackFree,
                attacker,
                attackModeCopy,
                new ActionModifier { proximity = AttackProximity.Range });
        }
    }
}
