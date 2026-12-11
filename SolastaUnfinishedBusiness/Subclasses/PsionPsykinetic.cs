using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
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

        var powerDestructiveTrance = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}DestructiveTrance")
            .SetGuiPresentation(Category.Feature)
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

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.PsionPsykinetic, 256))
            .AddFeaturesAtLevel(3, _autoPreparedSpells, featureSetTechniques)
            .AddFeaturesAtLevel(6, powerDestructiveTrance)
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

            foreach (var target in targets)
            {
                if (target.RulesetActor is not { IsDeadOrDyingOrUnconscious: false })
                {
                    continue;
                }

                PsionDisciplines.InflictDamage(attacker, target, bonus, DamageTypeForce);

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
