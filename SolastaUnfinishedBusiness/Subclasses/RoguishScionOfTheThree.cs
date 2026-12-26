using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using TA;
using SolastaUnfinishedBusiness.Api.GameExtensions;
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
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;

namespace SolastaUnfinishedBusiness.Subclasses;

// Scion of the Three (2024 tabletop, Heroes of Faerun), Rogue subclass
[UsedImplicitly]
public sealed class RoguishScionOfTheThree : AbstractSubclass
{
    private const string Name = "RoguishScionOfTheThree";

    private static readonly Dictionary<ulong, int3> Origins = [];
    private static readonly Dictionary<string, string> AllegianceDamage = [];

    private static FeatureDefinitionPower _powerBloodthirst;

    public RoguishScionOfTheThree()
    {
        // LEVEL 03

        // Bloodthirst (Tier 2: a Reaction power usable against any Bloodied enemy within 30 feet)

        _powerBloodthirst = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}Bloodthirst")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.DimensionDoor)
            .SetUsesAbilityBonus(ActivationTime.Reaction, RechargeRate.LongRest, AttributeDefinitions.Intelligence)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(MistyStep.EffectDescription)
                    .SetTargetingData(Side.All, RangeType.Distance, 8, TargetType.Position)
                    .SetDurationData(DurationType.Instantaneous)
                    .Build())
            .AddToDB();

        var bloodthirst = new BloodthirstBehavior();

        _powerBloodthirst.AddCustomSubFeatures(bloodthirst);

        // Dread Allegiance (Tier 2: chosen when the feature is learned)

        var featureSetAllegiance = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}DreadAllegiance")
            .SetGuiPresentation(Category.Feature)
            .SetMode(FeatureDefinitionFeatureSet.FeatureSetMode.Exclusion)
            .AddFeatureSet(
                BuildAllegiance("Bane", DamageAffinityPsychicResistance, DamageTypePsychic, DancingLights),
                BuildAllegiance("Bhaal", DamageAffinityPoisonResistance, DamageTypePoison, SpellsContext.BladeWard),
                BuildAllegiance("Myrkul", DamageAffinityNecroticResistance, DamageTypeNecrotic, ChillTouch))
            .AddToDB();

        // LEVEL 09

        // Strike Fear: the Terrify Cunning Strike option

        var featureStrikeFear = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}StrikeFear")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(Tabletop2024Context.PowerCunningStrikeTerrify)
            .AddToDB();

        // LEVEL 13

        // Aura of Malevolence

        var featureAura = FeatureDefinitionBuilder
            .Create($"Feature{Name}AuraOfMalevolence")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        // LEVEL 17

        // Dread Incarnate

        const string RegainBloodthirst = $"Power{Name}RegainBloodthirst";

        RestActivityDefinitionBuilder
            .Create($"RestActivity{Name}RegainBloodthirst")
            .SetGuiPresentation(RegainBloodthirst, Category.Feature)
            .AddCustomSubFeatures(new ValidateRestActivity(false, false))
            .SetRestData(
                RestDefinitions.RestStage.AfterRest,
                RestType.ShortRest,
                RestActivityDefinition.ActivityCondition.CanUsePower,
                PowerBundleContext.UseCustomRestPowerFunctorName,
                RegainBloodthirst)
            .AddToDB();

        var powerCutthroat = FeatureDefinitionPowerBuilder
            .Create(RegainBloodthirst)
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.Rest, RechargeRate.ShortRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, new PowerOrSpellFinishedByMeRegain())
            .AddToDB();

        var featureMurderousIntent = FeatureDefinitionBuilder
            .Create($"Feature{Name}MurderousIntent")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ModifyAdditionalDamageMurderousIntent())
            .AddToDB();

        var featureSetDreadIncarnate = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}DreadIncarnate")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerCutthroat, featureMurderousIntent)
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.RoguishScionOfTheThree, 256))
            .AddFeaturesAtLevel(3, _powerBloodthirst, featureSetAllegiance)
            .AddFeaturesAtLevel(9, featureStrikeFear)
            .AddFeaturesAtLevel(13, featureAura)
            .AddFeaturesAtLevel(17, featureSetDreadIncarnate)
            .AddToDB();

        bloodthirst.AuraFeature = featureAura;
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Rogue;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceRogueRoguishArchetypes;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static FeatureDefinitionFeatureSet BuildAllegiance(
        string god, FeatureDefinition resistance, string damageType, SpellDefinition cantrip)
    {
        var bonusCantrip = FeatureDefinitionBonusCantripsBuilder
            .Create($"BonusCantrip{Name}{god}")
            .SetGuiPresentationNoContent(true)
            .SetBonusCantrips(cantrip)
            .AddToDB();

        AllegianceDamage[$"FeatureSet{Name}{god}"] = damageType;

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}{god}")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(resistance, bonusCantrip)
            .AddToDB();
    }

    private static int IntelligenceModifier(RulesetCharacter character)
    {
        return AttributeDefinitions.ComputeAbilityScoreModifier(
            character.TryGetAttributeValue(AttributeDefinitions.Intelligence));
    }

    private static bool IsBloodied(GameLocationCharacter character)
    {
        var ruleset = character.RulesetCharacter;

        return ruleset is { IsDeadOrDyingOrUnconscious: false } &&
               ruleset.CurrentHitPoints * 2 <= ruleset.TryGetAttributeValue(AttributeDefinitions.HitPoints);
    }

    private sealed class PowerOrSpellFinishedByMeRegain : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            action.ActingCharacter.RulesetCharacter.UpdateUsageForPower(_powerBloodthirst, -1);

            yield break;
        }
    }

    // Murderous Intent: a 1 or a 2 on a Sneak Attack die counts as a 3, which on average adds half a point per die
    private sealed class ModifyAdditionalDamageMurderousIntent : IModifyAdditionalDamage
    {
        public void ModifyAdditionalDamage(
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            FeatureDefinitionAdditionalDamage featureDefinitionAdditionalDamage,
            List<EffectForm> actualEffectForms,
            ref DamageForm damageForm)
        {
            if (featureDefinitionAdditionalDamage.Name != "AdditionalDamageRogueSneakAttack" ||
                attacker.RulesetCharacter.GetClassLevel(CharacterClassDefinitions.Rogue) < 17)
            {
                return;
            }

            damageForm.BonusDamage += damageForm.DiceNumber / 2;
        }
    }

    private sealed class BloodthirstBehavior : IFilterTargetingPosition, IPowerOrSpellInitiatedByMe,
        IPowerOrSpellFinishedByMe, IValidatePowerUse
    {
        internal FeatureDefinition AuraFeature;

        public bool CanUsePower(RulesetCharacter character, FeatureDefinitionPower power)
        {
            var location = GameLocationCharacter.GetFromActor(character);

            return location != null &&
                   Gui.Battle != null &&
                   Gui.Battle.GetContenders(location, withinRange: 6).Any(IsBloodied);
        }

        public IEnumerator ComputeValidPositions(CursorLocationSelectPosition cursorLocationSelectPosition)
        {
            cursorLocationSelectPosition.validPositionsCache.Clear();

            var caster = cursorLocationSelectPosition.ActionParams.ActingCharacter;
            var positioningService = ServiceRepository.GetService<IGameLocationPositioningService>();

            foreach (var enemy in Gui.Battle.GetContenders(caster, withinRange: 6).Where(IsBloodied))
            {
                var boxInt = new BoxInt(enemy.LocationPosition, int3.zero, int3.zero);

                boxInt.Inflate(1, 0, 1);

                foreach (var position in boxInt.EnumerateAllPositionsWithin())
                {
                    if (position == enemy.LocationPosition ||
                        !positioningService.CanPlaceCharacter(
                            caster, position, CellHelpers.PlacementMode.Station) ||
                        !positioningService.CanCharacterStayAtPosition_Floor(
                            caster, position, onlyCheckCellsWithRealGround: true))
                    {
                        continue;
                    }

                    cursorLocationSelectPosition.validPositionsCache.Add(position);
                }

                if (cursorLocationSelectPosition.stopwatch.Elapsed.TotalMilliseconds > 0.5)
                {
                    yield return null;
                }
            }
        }

        public IEnumerator OnPowerOrSpellInitiatedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            Origins[action.ActingCharacter.Guid] = action.ActingCharacter.LocationPosition;

            yield break;
        }

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var attacker = action.ActingCharacter;
            var rulesetAttacker = attacker.RulesetCharacter;

            if (Gui.Battle == null)
            {
                yield break;
            }

            // Aura of Malevolence: Intelligence modifier damage around the space left and the destination space
            var hasOrigin = Origins.TryGetValue(attacker.Guid, out var origin);

            Origins.Remove(attacker.Guid);

            if (hasOrigin && RogueLevel(rulesetAttacker) >= 13)
            {
                var damageType = AllegianceDamage
                    .Where(x => HasFeature(rulesetAttacker, x.Key))
                    .Select(x => x.Value)
                    .FirstOrDefault();
                var amount = System.Math.Max(0, IntelligenceModifier(rulesetAttacker));

                if (damageType != null && amount > 0)
                {
                    foreach (var enemy in Gui.Battle.AllContenders
                                 .Where(x => x.IsOppositeSide(attacker.Side) &&
                                             x.RulesetActor is { IsDeadOrDyingOrUnconscious: false } &&
                                             (int3.Distance(x.LocationPosition, origin) <= 2 ||
                                              int3.Distance(x.LocationPosition, attacker.LocationPosition) <= 2))
                                 .ToList())
                    {
                        PsionDisciplines.InflictDamage(attacker, enemy, amount, damageType);
                    }
                }
            }

            // one melee attack against a Bloodied enemy next to the new position
            var target = Gui.Battle.GetContenders(attacker, withinRange: 1).FirstOrDefault(IsBloodied);

            if (target == null)
            {
                yield break;
            }

            var battleManager = ServiceRepository.GetService<IGameLocationBattleService>() as GameLocationBattleManager;
            var (mode, modifier) = attacker.GetFirstMeleeModeThatCanAttack(target, battleManager);

            if (mode == null)
            {
                yield break;
            }

            attacker.MyExecuteActionAttack(ActionDefinitions.Id.AttackFree, target, mode, modifier);
        }

        private static int RogueLevel(RulesetCharacter character)
        {
            return character.GetClassLevel(CharacterClassDefinitions.Rogue);
        }

        private static bool HasFeature(RulesetCharacter character, string featureName)
        {
            return character is RulesetCharacterHero hero &&
                   hero.ActiveFeatures.Values.Any(features => features.Any(f =>
                       f.Name == featureName ||
                       (f is FeatureDefinitionFeatureSet set && set.FeatureSet.Any(x => x.Name == featureName))));
        }
    }
}
