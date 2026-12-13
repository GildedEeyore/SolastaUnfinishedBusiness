using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TA;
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

    private static FeatureDefinitionPower _powerSafeHavenTeleport;

    // the Artificer whose maps the Safe Haven teleport can go to
    private static ulong _safeHavenSourceGuid;

    // creatures holding a map of the given Artificer (excluding the actor), within the range in squares if any
    private static List<GameLocationCharacter> GetAtlasHolders(
        GameLocationCharacter actor, ulong sourceGuid, int maxRange, bool includeSource = false)
    {
        var result = new List<GameLocationCharacter>();

        foreach (var other in ServiceRepository.GetService<IGameLocationCharacterService>().AllValidEntities)
        {
            if (other == actor ||
                other.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } rulesetOther ||
                (maxRange > 0 && !actor.IsWithinRange(other, maxRange)))
            {
                continue;
            }

            var isHolder = rulesetOther.TryGetConditionOfCategoryAndType(
                               AttributeDefinitions.TagEffect, _conditionAtlas.Name, out var condition) &&
                           condition.SourceGuid == sourceGuid;

            if (isHolder || (includeSource && rulesetOther.Guid == sourceGuid))
            {
                result.Add(other);
            }
        }

        return result;
    }

    // valid destinations are the spaces within 5 feet of a map holder (or of the Artificer when it is Safe Haven)
    private sealed class FilterTargetingPositionNearHolders(bool safeHaven) : IFilterTargetingPosition
    {
        public IEnumerator ComputeValidPositions(CursorLocationSelectPosition cursorLocationSelectPosition)
        {
            var actor = cursorLocationSelectPosition.ActionParams.ActingCharacter;
            var sourceGuid = safeHaven ? _safeHavenSourceGuid : actor.RulesetCharacter.Guid;
            var holders = GetAtlasHolders(actor, sourceGuid, safeHaven ? 0 : 6, safeHaven);
            var positioningService = ServiceRepository.GetService<IGameLocationPositioningService>();

            cursorLocationSelectPosition.validPositionsCache.Clear();

            foreach (var holder in holders)
            {
                for (var x = -1; x <= 1; x++)
                {
                    for (var y = -1; y <= 1; y++)
                    {
                        for (var z = -1; z <= 1; z++)
                        {
                            var position = new int3(
                                holder.LocationPosition.x + x,
                                holder.LocationPosition.y + y,
                                holder.LocationPosition.z + z);

                            if (cursorLocationSelectPosition.validPositionsCache.Contains(position) ||
                                !positioningService.CanPlaceCharacter(
                                    actor, position, CellHelpers.PlacementMode.Station) ||
                                !positioningService.CanCharacterStayAtPosition_Floor(
                                    actor, position, onlyCheckCellsWithRealGround: false))
                            {
                                continue;
                            }

                            cursorLocationSelectPosition.validPositionsCache.Add(position);
                        }
                    }
                }
            }

            yield break;
        }
    }

    // Ingenious Movement: you or a willing creature within 30 feet
    private sealed class ModifyTeleportEffectBehaviorIngeniousMovement : IModifyTeleportEffectBehavior
    {
        public bool AllyOnly => true;

        public bool TeleportSelf => false;

        public int MaxTargets => 1;
    }

    private sealed class FilterTargetingCharacterWithin30Feet : IFilterTargetingCharacter
    {
        public bool EnforceFullSelection => false;

        public bool IsValid(CursorLocationSelectTarget __instance, GameLocationCharacter target)
        {
            var actor = __instance.ActionParams.ActingCharacter;
            var isValid = target.RulesetCharacter != null && actor.IsWithinRange(target, 6);

            if (!isValid)
            {
                __instance.actionModifier.FailureFlags.Add("Failure/&MustBeWithin30ft");
            }

            return isValid;
        }
    }

    public InnovationCartographer()
    {
        //
        // LEVEL 03
        //

        // Cartographer Spells (Locate Object, Clairvoyance, Locate Creature and Scrying do not exist in the game and
        // have no equivalent: skipped. Dimension Door is the closest to Teleportation Circle)

        var mindSpike = SpellsContext.MindSpike;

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

        // Ingenious Movement: after a Flash of Genius, you or a willing creature within 30 feet can teleport up to
        // 30 feet. The engine can't chain it into the reaction, so it is a separate free power
        var powerIngeniousMovement = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}IngeniousMovement")
            .SetGuiPresentation(Category.Feature, MistyStep)
            .SetUsesAbilityBonus(ActivationTime.NoCost, RechargeRate.LongRest, AttributeDefinitions.Intelligence)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    // 60 feet to choose the destination of a target within 30 feet (see the targeting filter)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 12, TargetType.Position)
                    .InviteOptionalAlly()
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.TeleportToDestination, 6)
                            .Build())
                    .SetParticleEffectParameters(MistyStep)
                    .Build())
            .AddCustomSubFeatures(
                // required as in a feature set
                ClassHolder.Inventor,
                new ModifyTeleportEffectBehaviorIngeniousMovement(),
                new FilterTargetingCharacterWithin30Feet(),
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
                var hitPoints = atlas.Amount * 2;

                _safeHavenSourceGuid = atlas.SourceGuid;
                rulesetDefender.LogCharacterUsedFeature(feature);
                // the map is destroyed so the creature can't be saved again and again
                rulesetDefender.RemoveCondition(atlas);
                defender.MyExecuteActionStabilizeAndStandUp(hitPoints);
                // and it teleports within 5 feet of the Artificer or another map holder of its choice
                defender.MyExecuteActionPowerNoCost(PowerProvider.Get(_powerSafeHavenTeleport, rulesetDefender));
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

        // within 5 feet of a creature within 30 feet that holds one of your maps
        var powerPortalJumpAtlas = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}PortalJumpAtlas")
            .SetGuiPresentation(Category.Feature, MistyStep)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    // 35 feet: 30 feet to the map holder plus 5 feet
                    .SetTargetingData(Side.Ally, RangeType.Distance, 7, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.TeleportToDestination, 7)
                            .Build())
                    .SetParticleEffectParameters(MistyStep)
                    .Build())
            .AddCustomSubFeatures(
                // required as in a feature set
                ClassHolder.Inventor,
                new ValidatorsValidatePowerUse(c =>
                    HasHalfMovement(c) &&
                    GameLocationCharacter.GetFromActor(c) is { } location &&
                    GetAtlasHolders(location, c.Guid, 6).Count > 0),
                new FilterTargetingPositionNearHolders(false),
                new PowerOrSpellFinishedByMePortalJump())
            .AddToDB();

        _powerSafeHavenTeleport = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}SafeHavenTeleport")
            .SetGuiPresentation(Category.Feature, MistyStep, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, 100, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.TeleportToDestination, 100)
                            .Build())
                    .SetParticleEffectParameters(MistyStep)
                    .Build())
            .AddCustomSubFeatures(new FilterTargetingPositionNearHolders(true))
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}MappingMagic")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerIlluminatedCartography, powerPortalJump, powerPortalJumpAtlas)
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
            // a spell from the Cartographer Spells list, or a spell attack that hits a creature affected by your
            // Faerie Fire
            if (rulesetEffect is RulesetEffectSpell spell &&
                (CartographerSpells.Contains(spell.SpellDefinition) ||
                 (rulesetEffect.EffectDescription.RangeType is RangeType.MeleeHit or RangeType.RangeHit &&
                  HasMyFaerieFire(attacker, defender))))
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
            if (HasMyFaerieFire(attacker, defender))
            {
                AddBonus(attacker, actualEffectForms);
            }

            yield break;
        }

        // only your own Faerie Fire counts
        private static bool HasMyFaerieFire(GameLocationCharacter attacker, GameLocationCharacter defender)
        {
            var condition = FaerieFire.EffectDescription.EffectForms
                .FirstOrDefault(x => x.FormType == EffectForm.EffectFormType.Condition)?.ConditionForm
                .ConditionDefinition;

            return condition != null &&
                   defender.RulesetCharacter.TryGetConditionOfCategoryAndType(
                       AttributeDefinitions.TagEffect, condition.Name, out var active) &&
                   active.SourceGuid == attacker.RulesetCharacter.Guid;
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
