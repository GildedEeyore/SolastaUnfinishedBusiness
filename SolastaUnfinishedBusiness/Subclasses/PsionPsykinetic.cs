using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Properties;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Subclasses;

[UsedImplicitly]
public sealed class PsionPsykinetic : AbstractSubclass
{
    private const string Name = "PsionPsykinetic";

    private static FeatureDefinitionAutoPreparedSpells _autoPreparedSpells;

    private static ConditionDefinition _conditionCrushSlowed;
    private static ConditionDefinition _conditionBoosted;
    private static ConditionDefinition _conditionDisoriented;

    public PsionPsykinetic()
    {
        // LEVEL 03

        _autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation("ExpandedSpells", Category.Feature)
            .SetAutoTag("Origin")
            .SetSpellcastingClass(PsionClass.Class)
            .AddPreparedSpellGroup(3, SpellDefinitions.Levitate, SpellDefinitions.Shield, SpellDefinitions.Thunderwave)
            .AddPreparedSpellGroup(5, SpellDefinitions.Slow)
            .AddToDB();

        // Telekinetic Techniques: Telekinetic Propel without expending a Psionic Energy Die

        var pushTechnique = PsionClass.BuildPropelPower($"Power{Name}TelekineticTechniquesPush", false, false);
        var pullTechnique = PsionClass.BuildPropelPower($"Power{Name}TelekineticTechniquesPull", true, false);

        // average of a d4
        pushTechnique.EffectDescription.EffectForms[0].MotionForm.distance = 2;
        pullTechnique.EffectDescription.EffectForms[0].MotionForm.distance = 2;

        var featureSetTechniques = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}TelekineticTechniques")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(pushTechnique, pullTechnique)
            .AddToDB();

        // Destructive Trance

        var moveModeFly4 = GetDefinition<FeatureDefinitionMoveMode>("MoveModeFly4");

        var conditionDestructiveTrance = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionFlying, $"Condition{Name}DestructiveTrance")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .SetPossessive()
            .SetParentCondition(ConditionDefinitions.ConditionFlying)
            .SetFeatures(moveModeFly4)
            .AddToDB();

        conditionDestructiveTrance.ConditionTags.Clear();
        conditionDestructiveTrance.AddCustomSubFeatures(
            new MagicEffectBeforeHitConfirmedOnEnemyDestructiveTrance(conditionDestructiveTrance));

        var powerDestructiveTrance = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}DestructiveTrance")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite("PsionDestructiveTrance", Resources.PsionDestructiveTrance, 128))
            .SetSharedPool(ActivationTime.NoCost, PsionClass.PowerPsionicEnergyDice)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionDestructiveTrance))
                    .SetParticleEffectParameters(SpellDefinitions.Fly)
                    .Build())
            .AddToDB();

        // Rebounding Field (level 6)

        var featureReboundingField = FeatureDefinitionBuilder
            .Create($"Feature{Name}ReboundingField")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureReboundingField.AddCustomSubFeatures(new PhysicalAttackFinishedOnMeReboundingField(featureReboundingField));

        // Enhanced Telekinetic Crush (level 10)

        _conditionCrushSlowed = ConditionDefinitionBuilder
            .Create($"Condition{Name}EnhancedTelekineticCrush")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionSlowed)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create($"MovementAffinity{Name}EnhancedTelekineticCrush")
                    .SetGuiPresentationNoContent(true)
                    .SetBaseSpeedMultiplicativeModifier(0.5f)
                    .AddToDB())
            .AddToDB();

        var featureEnhancedTelekineticCrush = FeatureDefinitionBuilder
            .Create($"Feature{Name}EnhancedTelekineticCrush")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureEnhancedTelekineticCrush.AddCustomSubFeatures(
            new MagicEffectFinishedByMeEnhancedTelekineticCrush(featureEnhancedTelekineticCrush));

        // Heightened Telekinesis (level 14)

        var powerHeightenedTelekinesis = PsionClass.BuildSpellPower(
            $"Power{Name}HeightenedTelekinesis", GetDefinition<SpellDefinition>("Telekinesis"), 4, 1);

        // Stronger Telekinesis (level 3): Mage Hand range +30 feet

        var featureStrongerTelekinesis = FeatureDefinitionBuilder
            .Create($"Feature{Name}StrongerTelekinesis")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureStrongerTelekinesis.AddCustomSubFeatures(
            new ModifyEffectDescriptionStrongerTelekinesis(featureStrongerTelekinesis));

        // Telekinetic Techniques: effects when a creature fails its save against Telekinetic Propel

        _conditionBoosted = ConditionDefinitionBuilder
            .Create($"Condition{Name}TelekineticBoost")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHasted)
            .SetConditionType(ConditionType.Neutral)
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create($"MovementAffinity{Name}TelekineticBoost")
                    .SetGuiPresentationNoContent(true)
                    .SetBaseSpeedAdditiveModifier(2)
                    .AddToDB())
            .AddToDB();

        _conditionDisoriented = ConditionDefinitionBuilder
            .Create($"Condition{Name}TelekineticDisorient")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionConfused)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionActionAffinityBuilder
                    .Create($"ActionAffinity{Name}TelekineticDisorient")
                    .SetGuiPresentationNoContent(true)
                    .SetForbiddenActions(ActionDefinitions.Id.AttackOpportunity)
                    .AddToDB())
            .AddToDB();

        var featureTechniqueEffects = FeatureDefinitionBuilder
            .Create($"Feature{Name}TelekineticTechniquesEffects")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        featureTechniqueEffects.AddCustomSubFeatures(new TryAlterOutcomeSavingThrowTelekineticTechniques());

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.PsionPsykinetic, 256))
            .AddFeaturesAtLevel(3, _autoPreparedSpells, featureStrongerTelekinesis, featureSetTechniques,
                featureTechniqueEffects)
            .AddFeaturesAtLevel(6, powerDestructiveTrance, featureReboundingField)
            .AddFeaturesAtLevel(10, featureEnhancedTelekineticCrush)
            .AddFeaturesAtLevel(14, powerHeightenedTelekinesis)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => PsionClass.Class;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice => PsionClass.SubclassChoice;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    internal static void LateLoad()
    {
        PsionClass.AddLateAutoPreparedSpells(
            _autoPreparedSpells,
            (3, "CloudOfDaggers"), (5, "TelekineticCrush"), (9, "Telekinesis"), (9, "WallOfForce"));
    }

    //
    // Stronger Telekinesis
    //

    private sealed class ModifyEffectDescriptionStrongerTelekinesis(FeatureDefinition feature)
        : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition is SpellDefinition { Name: "MageHand" or "MageHandLegerdemian" } &&
                   character.HasAnyFeature(feature);
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            // +30 feet
            effectDescription.rangeParameter += 6;

            return effectDescription;
        }
    }

    //
    // Telekinetic Techniques
    //

    // when a creature fails its save against Telekinetic Propel: Boost (Speed +10 ft), Disorient (no Opportunity
    // Attacks) until the start of your next turn, or Telekinetic Bolt (force damage equal to the number rolled)
    private sealed class TryAlterOutcomeSavingThrowTelekineticTechniques : ITryAlterOutcomeSavingThrow
    {
        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            if (attacker == null ||
                helper != attacker ||
                savingThrowData.SaveOutcome != RollOutcome.Failure ||
                savingThrowData.SourceDefinition is not FeatureDefinitionPower power ||
                !(power.Name.StartsWith("PowerPsionPropel") || power.Name.Contains("TelekineticTechniques")) ||
                defender.RulesetActor is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;

            if (rulesetAttacker.GetSubclassLevel(PsionClass.Class, Name) < 3)
            {
                yield break;
            }

            var choice = 0;
            var options = new List<(string label, bool available)>
            {
                (Gui.Localize("Reaction/&CustomReactionPsykineticTechniqueNone"), true),
                (Gui.Localize("Reaction/&CustomReactionPsykineticTechniqueBoost"), true),
                (Gui.Localize("Reaction/&CustomReactionPsykineticTechniqueDisorient"), true),
                (Gui.Localize("Reaction/&CustomReactionPsykineticTechniqueBolt"), true)
            };

            yield return attacker.MyReactToSelectOption(
                attacker,
                "PsionicDiscipline",
                "CustomReactionPsykineticTechniqueDescription".Formatted(Category.Reaction, defender.Name),
                options,
                option => choice = option,
                battleManager: battleManager);

            switch (choice)
            {
                case 1:
                    AddCondition(defender.RulesetActor, _conditionBoosted, rulesetAttacker);
                    break;
                case 2:
                    AddCondition(defender.RulesetActor, _conditionDisoriented, rulesetAttacker);
                    break;
                case 3:
                    var dieType = power.Name.EndsWith("Die") ? PsionClass.GetDieType(rulesetAttacker) : DieType.D4;
                    var roll = RollDie(dieType, AdvantageType.None, out _, out _);

                    rulesetAttacker.ShowDieRoll(dieType, roll, title: Gui.Localize("Feature/&PowerPsionPropelPushTitle"));
                    PsionDisciplines.InflictDamage(attacker, defender, roll, DamageTypeForce);
                    break;
            }
        }

        private static void AddCondition(RulesetActor target, ConditionDefinition condition, RulesetCharacter source)
        {
            target.AddConditionOfCategory(
                AttributeDefinitions.TagEffect,
                RulesetCondition.CreateActiveCondition(
                    target.Guid,
                    condition,
                    DurationType.Round,
                    1,
                    TurnOccurenceType.StartOfTurn,
                    source.Guid,
                    source.CurrentFaction.Name));
        }
    }

    //
    // Destructive Trance: when you cast a Psion spell that expends a spell slot, roll your Psionic Energy Die and add
    // the number to one damage roll of that spell. The roll doesn't expend the die
    //

    private sealed class MagicEffectBeforeHitConfirmedOnEnemyDestructiveTrance(ConditionDefinition condition)
        : IMagicEffectBeforeHitConfirmedOnEnemy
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
            var rulesetAttacker = attacker.RulesetCharacter;

            if (!firstTarget ||
                rulesetEffect is not RulesetEffectSpell { SlotLevel: > 0 } spell ||
                spell.SpellRepertoire?.SpellCastingClass != PsionClass.Class ||
                !rulesetAttacker.HasConditionOfType(condition.Name))
            {
                yield break;
            }

            var damageForm = actualEffectForms.FirstOrDefault(x => x.FormType == EffectForm.EffectFormType.Damage);

            if (damageForm == null)
            {
                yield break;
            }

            damageForm.DamageForm.BonusDamage +=
                PsionClass.RollPsionicDice(rulesetAttacker, 1, condition.GuiPresentation.Title);
        }
    }

    //
    // Rebounding Field
    //

    // when Shield makes an attack miss, you can launch the force back at the attacker
    private sealed class PhysicalAttackFinishedOnMeReboundingField(FeatureDefinition feature)
        : IPhysicalAttackFinishedOnMe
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
            var rulesetDefender = defender.RulesetCharacter;

            // Shield grants +5 AC: the attack must have missed only because of it
            if (rollOutcome != RollOutcome.Failure ||
                rulesetDefender.GetSubclassLevel(PsionClass.Class, Name) < 6 ||
                !rulesetDefender.HasConditionOfType(ConditionDefinitions.ConditionShielded.Name) ||
                action.AttackSuccessDelta + 5 < 0 ||
                attacker.RulesetActor is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            var damage = 0;

            yield return PsionClass.PromptPsionicDice(
                defender,
                attacker,
                "CustomReactionPsionicDisciplineReboundingFieldDescription",
                1,
                count =>
                {
                    damage = PsionClass.RollPsionicDice(rulesetDefender, count, feature.GuiPresentation.Title) +
                             PsionClass.GetIntModifier(rulesetDefender);
                },
                battleManager,
                attacker.Name);

            if (damage <= 0)
            {
                yield break;
            }

            var saveDc = 8 + rulesetDefender.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus) +
                         PsionClass.GetIntModifier(rulesetDefender);
            var outcome = attacker.RulesetActor.MakeSimpleSavingThrow(
                AttributeDefinitions.Dexterity, saveDc, feature, damageType: DamageTypeForce);

            if (outcome is RollOutcome.Success or RollOutcome.CriticalSuccess)
            {
                damage /= 2;
            }

            PsionDisciplines.InflictDamage(defender, attacker, damage, DamageTypeForce);

            // whether the save fails or succeeds, you gain Temporary Hit Points equal to the damage dealt
            rulesetDefender.ReceiveTemporaryHitPoints(
                damage, DurationType.Minute, 1, TurnOccurenceType.EndOfTurn, rulesetDefender.Guid);
        }
    }

    //
    // Enhanced Telekinetic Crush
    //

    private sealed class MagicEffectFinishedByMeEnhancedTelekineticCrush(FeatureDefinition feature)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetAttacker = attacker.RulesetCharacter;

            if (action is not CharacterActionCastSpell { Countered: false, ExecutionFailed: false } actionCastSpell ||
                actionCastSpell.ActiveSpell.SpellDefinition.Name != "TelekineticCrush" ||
                rulesetAttacker.GetSubclassLevel(PsionClass.Class, Name) < 10 ||
                targets.Count == 0)
            {
                yield break;
            }

            var spent = false;
            var bonus = 0;

            yield return PsionClass.PromptPsionicDice(
                attacker,
                attacker,
                "CustomReactionPsionicDisciplineEnhancedTelekineticCrushDescription",
                1,
                count =>
                {
                    spent = true;
                    bonus = PsionClass.RollPsionicDice(rulesetAttacker, count, feature.GuiPresentation.Title);
                });

            if (!spent)
            {
                yield break;
            }

            // the number rolled is added to one damage roll of the spell
            var damaged = false;

            foreach (var target in targets)
            {
                if (target.RulesetActor is not { IsDeadOrDyingOrUnconscious: false })
                {
                    continue;
                }

                if (!damaged)
                {
                    damaged = true;
                    PsionDisciplines.InflictDamage(attacker, target, bonus, DamageTypeForce);
                }

                // Speed is halved until the start of your next turn
                target.RulesetCharacter.AddConditionOfCategory(
                    AttributeDefinitions.TagEffect,
                    RulesetCondition.CreateActiveCondition(
                        target.RulesetCharacter.Guid,
                        _conditionCrushSlowed,
                        DurationType.Round,
                        1,
                        TurnOccurenceType.StartOfTurn,
                        rulesetAttacker.Guid,
                        rulesetAttacker.CurrentFaction.Name));
            }
        }
    }
}
