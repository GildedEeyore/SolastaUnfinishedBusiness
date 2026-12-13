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
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static FeatureDefinitionAttributeModifier;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Subclasses;

// 2024 Artificer Cartographer (Eberron: Forge of the Artificer)
[UsedImplicitly]
public sealed class InnovationCartographer : AbstractSubclass
{
    private const string Name = "InnovationCartographer";

    private static readonly List<SpellDefinition> CartographerSpells = [];

    private static ConditionDefinition _conditionAtlas;

    public InnovationCartographer()
    {
        //
        // LEVEL 03
        //

        // Cartographer Spells (Locate Object, Clairvoyance, Locate Creature and Scrying do not exist in the game and
        // have no equivalent: skipped. Dimension Door is the closest to Teleportation Circle)

        var mindSpike = DatabaseRepository.GetDatabase<SpellDefinition>().GetElement("MindSpikeSpell");

        CartographerSpells.AddRange(
            [FaerieFire, GuidingBolt, HealingWord, mindSpike, CallLightning, Banishment, DimensionDoor]);

        var autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation(Category.Feature)
            .SetSpellcastingClass(InventorClass.Class)
            .SetAutoTag("InventorCartographer")
            .AddPreparedSpellGroup(3, FaerieFire, GuidingBolt, HealingWord)
            .AddPreparedSpellGroup(5, mindSpike)
            .AddPreparedSpellGroup(9, CallLightning)
            .AddPreparedSpellGroup(13, Banishment)
            .AddPreparedSpellGroup(17, DimensionDoor)
            .AddToDB();

        // Tools of the Trade (Calligrapher's Supplies and Cartographer's Tools do not exist in the game: the Scroll
        // Kit is the closest)

        var proficiencyToolsOfTheTrade = FeatureDefinitionProficiencyBuilder
            .Create($"Proficiency{Name}ToolsOfTheTrade")
            .SetGuiPresentation(Category.Feature)
            .SetProficiencies(ProficiencyType.ToolOrExpertise, ToolTypeDefinitions.ScrollKitType.Name)
            .AddToDB();

        // Adventurer's Atlas

        var featureSetAdventurersAtlas = BuildAdventurersAtlas();

        // Mapping Magic

        var featureSetMappingMagic = BuildMappingMagic();

        //
        // LEVEL 05
        //

        // Guided Precision

        var featureGuidedPrecision = FeatureDefinitionBuilder
            .Create($"Feature{Name}GuidedPrecision")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var guidedPrecision = new GuidedPrecisionBehavior(featureGuidedPrecision);

        featureGuidedPrecision.AddCustomSubFeatures(
            guidedPrecision, new PreventRemoveConcentrationOnDamageFaerieFire());

        //
        // LEVEL 09
        //

        // Ingenious Movement: Flash of Genius also lets you teleport up to 30 feet
        var powerIngeniousMovement = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}IngeniousMovement")
            .SetGuiPresentation(Category.Feature, MistyStep)
            .SetUsesAbilityBonus(ActivationTime.NoCost, RechargeRate.LongRest, AttributeDefinitions.Intelligence)
            .SetEffectDescription(EffectDescriptionBuilder.Create(MistyStep).Build())
            .AddCustomSubFeatures(
                // required as in a feature set
                ClassHolder.Inventor,
                // only after a Flash of Genius use that hasn't yet been paired with a teleport
                new ValidatorsValidatePowerUse(c =>
                {
                    var flash = DatabaseRepository.GetDatabase<FeatureDefinitionPower>()
                        .GetElement("PowerInventorFlashOfGeniusBonus");
                    var flashPower = PowerProvider.Get(flash, c);
                    var ingenious = PowerProvider.Get(IngeniousMovementTeleport, c);

                    return c.GetMaxUsesOfPower(flashPower) - c.GetRemainingUsesOfPower(flashPower) >
                           c.GetMaxUsesOfPower(ingenious) - c.GetRemainingUsesOfPower(ingenious);
                }))
            .AddToDB();

        var featureIngeniousMovement = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}IngeniousMovement")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerIngeniousMovement)
            .AddToDB();

        // the teleport is part of the Flash of Genius reaction of the Artificer
        IngeniousMovementTeleport = powerIngeniousMovement;

        //
        // LEVEL 15
        //

        // Superior Atlas: Safe Haven (Find the Path does not exist in the game: skipped)

        var featureSuperiorAtlas = FeatureDefinitionBuilder
            .Create($"Feature{Name}SuperiorAtlas")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        //
        // MAIN
        //

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.InnovationCartographer, 256))
            .AddFeaturesAtLevel(3,
                autoPreparedSpells, proficiencyToolsOfTheTrade, featureSetAdventurersAtlas, featureSetMappingMagic)
            .AddFeaturesAtLevel(5, featureGuidedPrecision)
            .AddFeaturesAtLevel(9, featureIngeniousMovement)
            .AddFeaturesAtLevel(15, featureSuperiorAtlas)
            .AddToDB();

        // maps of level 15 get the Safe Haven reaction through the atlas condition
        SuperiorAtlasLevel = 15;
    }

    internal static FeatureDefinitionPower IngeniousMovementTeleport { get; private set; }

    private static int SuperiorAtlasLevel { get; set; }

    internal override CharacterSubclassDefinition Subclass { get; }
    internal override CharacterClassDefinition Klass => InventorClass.Class;
    internal override FeatureDefinitionSubclassChoice SubclassChoice => InventorClass.SubclassChoice;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static int IntelligenceModifier(RulesetCharacter character)
    {
        var hero = character?.GetOriginalHero() ?? character;

        return hero == null
            ? 0
            : AttributeDefinitions.ComputeAbilityScoreModifier(
                hero.TryGetAttributeValue(AttributeDefinitions.Intelligence));
    }

    //
    // Adventurer's Atlas: up to 1 + Intelligence modifier (minimum 2) creatures get a magical map until you use the
    // feature again: +1d4 to Initiative rolls (a flat +2, the average rounded down) and, at level 15, Safe Haven.
    // The map-holder targeting rule has no equivalent in the game
    //

    private static FeatureDefinitionFeatureSet BuildAdventurersAtlas()
    {
        var safeHaven = FeatureDefinitionBuilder
            .Create($"Feature{Name}SafeHaven")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        safeHaven.AddCustomSubFeatures(new OnReducedToZeroHpByEnemySafeHaven(safeHaven));

        _conditionAtlas = ConditionDefinitionBuilder
            .Create($"Condition{Name}AdventurersAtlas")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionGuided)
            .SetPossessive()
            .SetAmountOrigin(ExtraOriginOfAmount.SourceClassLevel, InventorClass.ClassName)
            .SetFeatures(
                FeatureDefinitionAttributeModifierBuilder
                    .Create($"AttributeModifier{Name}AdventurersAtlasAwareness")
                    .SetGuiPresentation($"Condition{Name}AdventurersAtlas", Category.Condition, Gui.NoLocalization)
                    .SetModifier(AttributeModifierOperation.Additive, AttributeDefinitions.Initiative, 2)
                    .AddToDB(),
                safeHaven)
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}AdventurersAtlas")
            .SetGuiPresentation(Category.Feature, MagicMissile)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.UntilLongRest)
                    .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique, 2)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(_conditionAtlas))
                    .Build())
            .AddCustomSubFeatures(
                // required as in a feature set
                ClassHolder.Inventor,
                new ModifyEffectDescriptionAtlas())
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}AdventurersAtlas")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(power)
            .AddToDB();
    }

    private sealed class ModifyEffectDescriptionAtlas : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == $"Power{Name}AdventurersAtlas";
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            effectDescription.targetParameter = System.Math.Max(2, 1 + IntelligenceModifier(character));

            return effectDescription;
        }
    }

    // Safe Haven (level 15): when a map holder would be reduced to 0 Hit Points they can destroy the map to drop to
    // twice your Artificer level in Hit Points instead (the teleport next to you or another holder is not supported)
    private sealed class OnReducedToZeroHpByEnemySafeHaven(FeatureDefinition feature) : IOnReducedToZeroHpByEnemy
    {
        public IEnumerator HandleReducedToZeroHpByEnemy(
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RulesetEffect activeEffect)
        {
            var rulesetDefender = defender.RulesetCharacter;

            if (!rulesetDefender.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, _conditionAtlas.Name, out var atlas) ||
                atlas.Amount < SuperiorAtlasLevel)
            {
                yield break;
            }

            yield return defender.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                "SafeHaven",
                "CustomReactionSafeHavenDescription".Localized(Category.Reaction),
                ReactionValidated);

            yield break;

            void ReactionValidated()
            {
                rulesetDefender.LogCharacterUsedFeature(feature);
                rulesetDefender.RemoveCondition(atlas);
                defender.MyExecuteActionStabilizeAndStandUp(atlas.Amount * 2);
            }
        }
    }

    //
    // Mapping Magic: Illuminated Cartography (Faerie Fire without a slot, Intelligence modifier uses) and Portal
    // Jump (spend half your movement to teleport up to 10 feet)
    //

    private static FeatureDefinitionFeatureSet BuildMappingMagic()
    {
        var powerIlluminatedCartography = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}IlluminatedCartography")
            .SetGuiPresentation(Category.Feature, FaerieFire)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest, 1, 0)
            .SetEffectDescription(EffectDescriptionBuilder.Create(FaerieFire).Build())
            .AddToDB();

        powerIlluminatedCartography.AddCustomSubFeatures(
            // required as in a feature set
            ClassHolder.Inventor,
            HasModifiedUses.Marker,
            new IntelligenceModifierPool(powerIlluminatedCartography));

        var portalJumpEffect = EffectDescriptionBuilder.Create(MistyStep).Build();

        // 10 feet
        portalJumpEffect.rangeParameter = 2;

        var powerPortalJump = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}PortalJump")
            .SetGuiPresentation(Category.Feature, MistyStep)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(portalJumpEffect)
            .AddCustomSubFeatures(
                // required as in a feature set
                ClassHolder.Inventor,
                new ValidatorsValidatePowerUse(HasHalfMovement),
                new PowerOrSpellFinishedByMePortalJump())
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}MappingMagic")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerIlluminatedCartography, powerPortalJump)
            .AddToDB();
    }

    private static bool HasHalfMovement(RulesetCharacter character)
    {
        var location = GameLocationCharacter.GetFromActor(character);

        return location != null &&
               Gui.Battle != null &&
               location.MaxTacticalMoves > 0 &&
               location.MaxTacticalMoves - location.UsedTacticalMoves >= location.MaxTacticalMoves / 2;
    }

    private sealed class IntelligenceModifierPool(FeatureDefinitionPower pool) : IModifyPowerPoolAmount
    {
        public FeatureDefinitionPower PowerPool => pool;

        public int PoolChangeAmount(RulesetCharacter character)
        {
            return System.Math.Max(1, IntelligenceModifier(character));
        }
    }

    private sealed class PowerOrSpellFinishedByMePortalJump : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var character = action.ActingCharacter;

            character.UsedTacticalMoves += character.MaxTacticalMoves / 2;

            yield break;
        }
    }

    //
    // Guided Precision: once per turn, whenever you cast a spell from your Cartographer Spells list or hit a creature
    // affected by your Faerie Fire with an attack roll, add your Intelligence modifier to one damage roll
    //

    private sealed class GuidedPrecisionBehavior(FeatureDefinition feature)
        : IMagicEffectBeforeHitConfirmedOnEnemy, IPhysicalAttackBeforeHitConfirmedOnEnemy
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
            if (rulesetEffect is RulesetEffectSpell spell &&
                CartographerSpells.Contains(spell.SpellDefinition))
            {
                AddBonus(attacker, actualEffectForms);
            }

            yield break;
        }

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
            var condition = FaerieFire.EffectDescription.EffectForms
                .FirstOrDefault(x => x.FormType == EffectForm.EffectFormType.Condition)?.ConditionForm
                .ConditionDefinition;

            if (condition != null && defender.RulesetCharacter.HasConditionOfType(condition.Name))
            {
                AddBonus(attacker, actualEffectForms);
            }

            yield break;
        }

        private void AddBonus(GameLocationCharacter attacker, List<EffectForm> actualEffectForms)
        {
            var damage = actualEffectForms.FirstOrDefault(x => x.FormType == EffectForm.EffectFormType.Damage);

            if (damage == null || !attacker.OncePerTurnIsValid(feature.Name))
            {
                return;
            }

            attacker.SetSpecialFeatureUses(feature.Name, 1);
            attacker.RulesetCharacter.LogCharacterUsedFeature(feature);
            damage.DamageForm.BonusDamage += System.Math.Max(0, IntelligenceModifier(attacker.RulesetCharacter));
        }
    }

    // taking damage can't cause you to lose Concentration on Faerie Fire
    private sealed class PreventRemoveConcentrationOnDamageFaerieFire : IPreventRemoveConcentrationOnDamage
    {
        public SpellDefinition[] SpellsThatShouldNotRollConcentrationCheckFromDamage(RulesetCharacter rulesetCharacter)
        {
            return [FaerieFire];
        }
    }
}
