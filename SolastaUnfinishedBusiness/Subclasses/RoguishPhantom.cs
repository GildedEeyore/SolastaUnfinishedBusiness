using System.Collections;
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
using SolastaUnfinishedBusiness.Properties;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionAdditionalDamages;

namespace SolastaUnfinishedBusiness.Subclasses;

// Phantom (2024 tabletop, Ravenloft), Rogue subclass
[UsedImplicitly]
public sealed class RoguishPhantom : AbstractSubclass
{
    private const string Name = "RoguishPhantom";
    private const string KeyWails = "RoguishPhantomWails";

    private static FeatureDefinitionPower _powerWails;
    private static FeatureDefinitionPower _powerTrinkets;
    private static ConditionDefinition _conditionLifeEssence;

    public RoguishPhantom()
    {
        // LEVEL 03

        // Whispers of the Dead (Tier 2: one skill proficiency chosen when the feature is learned)

        var pointPoolWhispers = FeatureDefinitionPointPoolBuilder
            .Create($"PointPool{Name}WhispersOfTheDead")
            .SetGuiPresentation(Category.Feature)
            .SetPool(HeroDefinitions.PointsPoolType.Skill, 1)
            .AddToDB();

        // Wails from the Grave

        _powerWails = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}WailsFromTheGrave")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest, 1, 0)
            .AddCustomSubFeatures(
                // required as in a feature set
                ClassHolder.Rogue,
                HasModifiedUses.Marker,
                ModifyPowerVisibility.Hidden,
                new DexterityModifierPool())
            .AddToDB();

        var featureWails = FeatureDefinitionBuilder
            .Create($"Feature{Name}WailsFromTheGrave")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new PhysicalAttackFinishedByMeWails())
            .AddToDB();

        var featureSetWails = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}WailsFromTheGrave")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(_powerWails, featureWails)
            .AddToDB();

        // LEVEL 09

        // Tokens of the Departed: soul trinkets are a hidden pool (2, then 3 at level 13 and 4 at level 17)

        _powerTrinkets = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}SoulTrinkets")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest, 1, 0)
            .AddCustomSubFeatures(
                // required as in a feature set
                ClassHolder.Rogue,
                HasModifiedUses.Marker,
                ModifyPowerVisibility.Hidden,
                new TrinketPool())
            .AddToDB();

        _conditionLifeEssence = ConditionDefinitionBuilder
            .Create($"Condition{Name}LifeEssence")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(FeatureDefinitionDeathSavingThrowAffinitys.DeathSavingThrowAffinityBeaconOfHope)
            .AddToDB();

        // Spirit Query (Tier 2: Detect Evil and Good as Augury is not in the game; Constitution casting ability)

        var powerSpiritQuery = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}SpiritQuery")
            .SetGuiPresentation(Category.Feature, DetectEvilAndGood)
            .SetSharedPool(ActivationTime.Action, _powerTrinkets)
            .SetExplicitAbilityScore(AttributeDefinitions.Constitution)
            .SetEffectDescription(EffectDescriptionBuilder.Create(DetectEvilAndGood).Build())
            .AddCustomSubFeatures(new RefreshTrinketsAfterUse())
            .AddToDB();

        // Voice of Death (Tier 2: Comprehend Languages as Speak with Dead is not in the game)

        var powerVoiceOfDeath = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}VoiceOfDeath")
            .SetGuiPresentation(Category.Feature, ComprehendLanguages)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.ShortRest)
            .SetExplicitAbilityScore(AttributeDefinitions.Dexterity)
            .SetEffectDescription(EffectDescriptionBuilder.Create(ComprehendLanguages).Build())
            .AddToDB();

        var featureTokens = FeatureDefinitionBuilder
            .Create($"Feature{Name}TokensOfTheDeparted")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new TokensBehavior())
            .AddToDB();

        var featureSetTokens = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}TokensOfTheDeparted")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(_powerTrinkets, featureTokens, powerSpiritQuery, powerVoiceOfDeath)
            .AddToDB();

        // LEVEL 13

        // Ghost Walk (Hazy Form and Flight; Incorporeal Movement is not part of the implementation)

        var conditionGhostWalk = ConditionDefinitionBuilder
            .Create($"Condition{Name}GhostWalk")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionFlyingAdaptive)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create($"CombatAffinity{Name}HazyForm")
                    .SetGuiPresentation($"Condition{Name}GhostWalk", Category.Condition)
                    .SetAttackOnMeAdvantage(AdvantageType.Disadvantage)
                    .AddToDB())
            .AddToDB();

        var effectGhostWalk = EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Minute, 10)
            .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
            .SetEffectForms(
                EffectFormBuilder.ConditionForm(conditionGhostWalk),
                EffectFormBuilder.ConditionForm(ConditionDefinitions.ConditionFlyingAdaptive))
            .SetParticleEffectParameters(Blur)
            .Build();

        var powerGhostWalk = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}GhostWalk")
            .SetGuiPresentation(Category.Feature, Blur)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(effectGhostWalk)
            .AddToDB();

        var powerGhostWalkTrinket = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}GhostWalkTrinket")
            .SetGuiPresentation(Category.Feature, Blur)
            .SetSharedPool(ActivationTime.BonusAction, _powerTrinkets)
            .SetEffectDescription(effectGhostWalk)
            .AddCustomSubFeatures(new RefreshTrinketsAfterUse())
            .AddToDB();

        var featureSetGhostWalk = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}GhostWalk")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerGhostWalk, powerGhostWalkTrinket)
            .AddToDB();

        // LEVEL 17

        // Death's Friend

        var featureDeathsFriend = FeatureDefinitionBuilder
            .Create($"Feature{Name}DeathsFriend")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new DeathsFriendBehavior())
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.RoguishPhantom, 256))
            .AddFeaturesAtLevel(3, pointPoolWhispers, featureSetWails)
            .AddFeaturesAtLevel(9, featureSetTokens)
            .AddFeaturesAtLevel(13, featureSetGhostWalk)
            .AddFeaturesAtLevel(17, featureDeathsFriend)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Rogue;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceRogueRoguishArchetypes;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static int RogueLevel(RulesetCharacter character)
    {
        return character.GetClassLevel(CharacterClassDefinitions.Rogue);
    }

    private static int Trinkets(RulesetCharacter character)
    {
        return character.GetRemainingPowerUses(_powerTrinkets);
    }

    // Life Essence: the death saving throw advantage lasts while at least one soul trinket remains
    private static void RefreshLifeEssence(RulesetCharacter character)
    {
        if (character == null)
        {
            return;
        }

        var has = character.HasConditionOfType(_conditionLifeEssence.Name);
        var want = RogueLevel(character) >= 9 && Trinkets(character) > 0;

        if (want && !has)
        {
            character.InflictCondition(
                _conditionLifeEssence.Name,
                DurationType.Permanent,
                0,
                TurnOccurenceType.StartOfTurn,
                AttributeDefinitions.TagEffect,
                character.guid,
                character.CurrentFaction.Name,
                1,
                _conditionLifeEssence.Name,
                0,
                0,
                0);
        }
        else if (!want && has)
        {
            character.RemoveAllConditionsOfType(_conditionLifeEssence.Name);
        }
    }

    private static void GainTrinket(RulesetCharacter character)
    {
        // gaining one at the maximum replaces an existing one, so the count is unchanged
        if (Trinkets(character) < MaxTrinkets(character))
        {
            character.UpdateUsageForPower(_powerTrinkets, -1);
        }

        RefreshLifeEssence(character);
    }

    private static int MaxTrinkets(RulesetCharacter character)
    {
        var level = RogueLevel(character);

        return level >= 17 ? 4 : level >= 13 ? 3 : 2;
    }

    private sealed class DexterityModifierPool : IModifyPowerPoolAmount
    {
        public FeatureDefinitionPower PowerPool => _powerWails;

        public int PoolChangeAmount(RulesetCharacter character)
        {
            return System.Math.Max(1, AttributeDefinitions.ComputeAbilityScoreModifier(
                character.TryGetAttributeValue(AttributeDefinitions.Dexterity)));
        }
    }

    private sealed class TrinketPool : IModifyPowerPoolAmount
    {
        public FeatureDefinitionPower PowerPool => _powerTrinkets;

        public int PoolChangeAmount(RulesetCharacter character)
        {
            return MaxTrinkets(character);
        }
    }

    private sealed class RefreshTrinketsAfterUse : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            RefreshLifeEssence(action.ActingCharacter.RulesetCharacter);

            yield break;
        }
    }

    // Life Essence (Constitution saving throws) and Draw of Death, and the gain of trinkets on a death
    private sealed class TokensBehavior : IRollSavingThrowInitiated, IOnReducedToZeroHpByMeOrAlly,
        ICharacterTurnStartListener
    {
        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            RefreshLifeEssence(locationCharacter.RulesetCharacter);
        }

        public IEnumerator HandleReducedToZeroHpByMeOrAlly(
            GameLocationCharacter attacker,
            GameLocationCharacter downedCreature,
            GameLocationCharacter ally,
            RulesetAttackMode attackMode,
            RulesetEffect activeEffect)
        {
            var character = ally.RulesetCharacter;

            if (character is not { IsDeadOrDyingOrUnconscious: false } ||
                RogueLevel(character) < 9 ||
                !ally.CanReact() ||
                int3.Distance(ally.LocationPosition, downedCreature.LocationPosition) > 6)
            {
                yield break;
            }

            // gaining a soul trinket is a Reaction
            ally.SpendActionType(ActionDefinitions.ActionType.Reaction);
            GainTrinket(character);
        }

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
                rulesetActorDefender is not RulesetCharacter character ||
                Trinkets(character) == 0)
            {
                return;
            }

            advantageTrends.Add(new TrendInfo(1, FeatureSourceType.CharacterFeature,
                $"Feature{Name}TokensOfTheDeparted", null));
        }
    }

    // Draw of Death: a soul trinket when rolling Initiative with none left
    private sealed class DeathsFriendBehavior : ICharacterBattleStartedListener
    {
        public void OnCharacterBattleStarted(GameLocationCharacter locationCharacter, bool surprise)
        {
            var character = locationCharacter.RulesetCharacter;

            if (character is not { IsDeadOrDyingOrUnconscious: false } ||
                RogueLevel(character) < 17 ||
                Trinkets(character) > 0)
            {
                return;
            }

            GainTrinket(character);
        }
    }

    // Wails from the Grave: right after Sneak Attack damage on your turn, a second creature within 30 feet of the
    // target takes Necrotic damage equal to half the Sneak Attack dice (rounded up). Death's Knell: with no uses
    // left, a soul trinket pays for it. Death's Lament: from level 17 the first creature takes it too.
    private sealed class PhysicalAttackFinishedByMeWails : IPhysicalAttackFinishedByMe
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
            var rulesetAttacker = attacker.RulesetCharacter;

            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                Gui.Battle == null ||
                Gui.Battle.ActiveContender != attacker ||
                rulesetAttacker is not { IsDeadOrDyingOrUnconscious: false } ||
                !attacker.UsedSpecialFeatures.ContainsKey(AdditionalDamageRogueSneakAttack.Name) ||
                attacker.UsedSpecialFeatures.ContainsKey(KeyWails))
            {
                yield break;
            }

            attacker.UsedSpecialFeatures.Add(KeyWails, 1);

            var level = RogueLevel(rulesetAttacker);
            var second = Gui.Battle
                .GetContenders(defender, isOppositeSide: false, withinRange: 6)
                .Where(x => x != attacker)
                .OrderBy(x => int3.Distance(x.LocationPosition, defender.LocationPosition))
                .FirstOrDefault();

            if (second == null)
            {
                yield break;
            }

            if (rulesetAttacker.GetRemainingPowerUses(_powerWails) > 0)
            {
                rulesetAttacker.UpdateUsageForPower(_powerWails, 1);
            }
            else if (level >= 9 && Trinkets(rulesetAttacker) > 0)
            {
                rulesetAttacker.UpdateUsageForPower(_powerTrinkets, 1);
                RefreshLifeEssence(rulesetAttacker);
            }
            else
            {
                attacker.UsedSpecialFeatures.Remove(KeyWails);

                yield break;
            }

            var sneakDice = (level + 1) / 2;
            var dice = (sneakDice + 1) / 2;
            var total = 0;

            for (var i = 0; i < dice; i++)
            {
                total += rulesetAttacker.RollDie(DieType.D6, RollContext.None, false, AdvantageType.None, out _, out _);
            }

            PsionDisciplines.InflictDamage(attacker, second, total, DamageTypeNecrotic);

            if (level >= 17 && defender.RulesetActor is { IsDeadOrDyingOrUnconscious: false })
            {
                PsionDisciplines.InflictDamage(attacker, defender, total, DamageTypeNecrotic);
            }
        }
    }
}
