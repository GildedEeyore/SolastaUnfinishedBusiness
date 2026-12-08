using JetBrains.Annotations;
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

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.MartialForceKnight, 256))
            .AddFeaturesAtLevel(3, _autoPreparedSpells, featureSetTechniques)
            .AddFeaturesAtLevel(6, powerDestructiveTrance)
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
}
