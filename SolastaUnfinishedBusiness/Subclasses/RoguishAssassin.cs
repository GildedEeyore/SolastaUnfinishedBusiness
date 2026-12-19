using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Subclasses;

// 2024 Player's Handbook Assassin
[UsedImplicitly]
public sealed class RoguishAssassin : AbstractSubclass
{
    internal const string Name = "RoguishAssassin";

    private const string SteadyAimPowerName = "PowerFeatSteadyAim";
    private const string SteadyAimRestrainedName = "ConditionFeatSteadyAimRestrained";
    private const string CunningStrikePoisonName = "PowerRogueCunningStrikePoison";

    public RoguishAssassin()
    {
        // LEVEL 3

        // Assassinate: Initiative advantage, Surprising Strikes advantage and extra damage

        var combatAffinityInitiative = FeatureDefinitionCombatAffinityBuilder
            .Create($"CombatAffinity{Name}AssassinateInitiative")
            .SetGuiPresentationNoContent(true)
            .SetInitiativeAffinity(AdvantageType.Advantage)
            .AddToDB();

        var featureSurprisingStrikes = FeatureDefinitionBuilder
            .Create($"Feature{Name}SurprisingStrikes")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        featureSurprisingStrikes.AddCustomSubFeatures(new CustomBehaviorSurprisingStrikes(featureSurprisingStrikes));

        var additionalDamageSurprisingStrikes = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{Name}SurprisingStrikes")
            .SetGuiPresentationNoContent(true)
            .SetNotificationTag("SurprisingStrikes")
            .SetFrequencyLimit(FeatureLimitedUsage.OncePerTurn)
            .SetTriggerCondition(ExtraAdditionalDamageTriggerCondition.SourceIsSneakingAttackFirstRound)
            .SetRequiredProperty(RestrictedContextRequiredProperty.FinesseOrRangeWeapon)
            .SetDamageValueDetermination(ExtraAdditionalDamageValueDetermination.FlatWithProgression)
            .SetAdvancement(AdditionalDamageAdvancement.ClassLevel)
            // required as in a feature set
            .AddCustomSubFeatures(ClassHolder.Rogue)
            .AddToDB();

        var featureSetAssassinate = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}Assassinate")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(combatAffinityInitiative, featureSurprisingStrikes, additionalDamageSurprisingStrikes)
            .AddToDB();

        // Assassin's Tools

        var proficiencyAssassinsTools = FeatureDefinitionProficiencyBuilder
            .Create($"Proficiency{Name}AssassinsTools")
            .SetGuiPresentation(Category.Feature)
            .SetProficiencies(ProficiencyType.Tool,
                ToolTypeDefinitions.DisguiseKitType.Name,
                ToolTypeDefinitions.PoisonersKitType.Name)
            .AddToDB();

        // the Poisoner's Kit and the Disguise Kit proficiencies come with the kits themselves
        // (the game has no Disguise Kit item, so only the Poisoner's Kit can be handed over)

        var featureAssassinsKits = FeatureDefinitionBuilder
            .Create($"Feature{Name}AssassinsKits")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new CustomLevelUpLogicAssassinsKits())
            .AddToDB();

        // LEVEL 9

        // Roving Aim as a stand-alone Steady Aim, used only when the 2024 Steady Aim setting is off

        var steadyAim = Tabletop2024Context.PowerFeatSteadyAim;

        _powerRovingAim = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}RovingAim")
            .SetGuiPresentation(Category.Feature, steadyAim.GuiPresentation.SpriteReference)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(steadyAim.EffectDescription)
                    .SetEffectForms(steadyAim.EffectDescription.EffectForms
                        .Where(x => !(x.FormType == EffectForm.EffectFormType.Condition &&
                                      x.ConditionForm.ConditionDefinition != null &&
                                      x.ConditionForm.ConditionDefinition.Name == SteadyAimRestrainedName))
                        .ToArray())
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(c => GameLocationCharacter.GetFromActor(c) is { UsedTacticalMoves: 0 }))
            .AddToDB();

        // Infiltration Expertise: Roving Aim (Masterful Mimicry has no game mechanic)

        var featureRovingAim = FeatureDefinitionBuilder
            .Create($"Feature{Name}InfiltrationExpertise")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ModifyEffectDescriptionRovingAim())
            .AddToDB();

        // LEVEL 13

        // Envenom Weapons

        var featureEnvenomWeapons = FeatureDefinitionBuilder
            .Create($"Feature{Name}EnvenomWeapons")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ModifyEffectDescriptionEnvenomWeapons())
            .AddToDB();

        // LEVEL 17

        // Death Strike

        var featureDeathStrike = FeatureDefinitionBuilder
            .Create($"Feature{Name}DeathStrike")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureDeathStrike.AddCustomSubFeatures(new PhysicalAttackBeforeHitConfirmedOnEnemyDeathStrike(featureDeathStrike));

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.RoguishAssassin, 256))
            .AddFeaturesAtLevel(3, featureSetAssassinate, proficiencyAssassinsTools, featureAssassinsKits)
            .AddFeaturesAtLevel(9, featureRovingAim)
            .AddFeaturesAtLevel(13, featureEnvenomWeapons)
            .AddFeaturesAtLevel(17, featureDeathStrike)
            .AddToDB();

        RefreshStandaloneFeatures();
    }

    private static FeatureDefinitionPower _powerRovingAim;
    private static CharacterSubclassDefinition _subclass;

    // The Assassin relies on Steady Aim (Roving Aim) and Cunning Strike (Envenom Weapons), which only exist on the
    // Rogue when the 2024 settings are on. Otherwise the subclass brings them itself, so nothing silently fails
    // and there are never two buttons
    internal static void RefreshStandaloneFeatures()
    {
        _subclass ??= DatabaseRepository.GetDatabase<CharacterSubclassDefinition>()
            .TryGetElement(Name, out var subclass)
            ? subclass
            : null;

        if (_subclass == null || _powerRovingAim == null)
        {
            return;
        }

        var cunningStrike = Tabletop2024Context._featureSetRogueCunningStrike;

        _subclass.FeatureUnlocks.RemoveAll(x =>
            x.FeatureDefinition == _powerRovingAim ||
            x.FeatureDefinition == cunningStrike);

        if (!Main.Settings.EnableRogueSteadyAim2024)
        {
            _subclass.FeatureUnlocks.Add(new FeatureUnlockByLevel(_powerRovingAim, 9));
        }

        if (cunningStrike != null && !Main.Settings.EnableRogueCunningStrike2024)
        {
            _subclass.FeatureUnlocks.Add(new FeatureUnlockByLevel(cunningStrike, 5));
        }

        _subclass.FeatureUnlocks.Sort(Sorting.CompareFeatureUnlock);
    }

    private sealed class CustomLevelUpLogicAssassinsKits : ICustomLevelUpLogic
    {
        public void ApplyFeature(RulesetCharacterHero hero, string tag)
        {
            hero.GrantItem(GetDefinition<ItemDefinition>("PoisonersKit"), false);
        }

        public void RemoveFeature(RulesetCharacterHero hero, string tag)
        {
            // nothing to remove: the kit stays in the inventory
        }
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Rogue;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceRogueRoguishArchetypes;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    //
    // Surprising Strikes: advantage on attack rolls against creatures that haven't taken a turn in the first round
    //

    private sealed class CustomBehaviorSurprisingStrikes(FeatureDefinition featureDefinition)
        : IModifyAttackActionModifier
    {
        private readonly TrendInfo _trendInfo =
            new(1, FeatureSourceType.CharacterFeature, featureDefinition.Name, featureDefinition);

        public void OnAttackComputeModifier(
            RulesetCharacter myself,
            RulesetCharacter defender,
            BattleDefinitions.AttackProximity attackProximity,
            RulesetAttackMode attackMode,
            string effectName,
            ref ActionModifier attackModifier)
        {
            var battle = Gui.Battle;

            // the attack that starts a combat is part of its first round
            if (battle == null)
            {
                attackModifier.AttackAdvantageTrends.Add(_trendInfo);

                return;
            }

            if (battle.CurrentRound > 1)
            {
                return;
            }

            var gameLocationAttacker = GameLocationCharacter.GetFromActor(myself);
            var gameLocationDefender = GameLocationCharacter.GetFromActor(defender);

            if (gameLocationAttacker == null || gameLocationDefender == null)
            {
                return;
            }

            var attackerOrder = battle.initiativeSortedContenders.IndexOf(gameLocationAttacker);
            var defenderOrder = battle.initiativeSortedContenders.IndexOf(gameLocationDefender);

            // a creature earlier in the initiative order than the Assassin has already taken its turn
            if (defenderOrder >= 0 && attackerOrder > defenderOrder)
            {
                return;
            }

            attackModifier.AttackAdvantageTrends.Add(_trendInfo);
        }
    }

    //
    // Roving Aim: Steady Aim doesn't reduce the Speed to 0
    //

    private sealed class ModifyEffectDescriptionRovingAim : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == SteadyAimPowerName &&
                   character.GetSubclassLevel(CharacterClassDefinitions.Rogue, Name) >= 9;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            effectDescription.EffectForms.RemoveAll(x =>
                x.FormType == EffectForm.EffectFormType.Condition &&
                x.ConditionForm.ConditionDefinition != null &&
                x.ConditionForm.ConditionDefinition.Name == SteadyAimRestrainedName);

            return effectDescription;
        }
    }

    //
    // Envenom Weapons: the Poison option of Cunning Strike also deals 2d6 Poison damage on a failed save
    //

    private sealed class ModifyEffectDescriptionEnvenomWeapons
        : IModifyEffectDescription, IModifyDamageAffinity, IPowerOrSpellInitiatedByMe, IPowerOrSpellFinishedByMe
    {
        // true only while the Poison option of Cunning Strike is being resolved
        private static bool _envenomActive;

        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == CunningStrikePoisonName &&
                   character.GetSubclassLevel(CharacterClassDefinitions.Rogue, Name) >= 13;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            effectDescription.EffectForms.Add(
                EffectFormBuilder
                    .Create()
                    .HasSavingThrow(EffectSavingThrowType.Negates)
                    .SetDamageForm(DamageTypePoison, 2, DieType.D6)
                    .Build());

            return effectDescription;
        }

        // Poison damage dealt by Envenom Weapons ignores Resistance to Poison damage
        public void ModifyDamageAffinity(RulesetActor defender, RulesetActor attacker, List<FeatureDefinition> features)
        {
            if (!_envenomActive)
            {
                return;
            }

            features.RemoveAll(x =>
                x is IDamageAffinityProvider
                {
                    DamageAffinityType: DamageAffinityType.Resistance, DamageType: DamageTypePoison
                });
        }

        public IEnumerator OnPowerOrSpellInitiatedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            _envenomActive = baseDefinition.Name == CunningStrikePoisonName;

            yield break;
        }

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            _envenomActive = false;

            yield break;
        }
    }

    //
    // Death Strike: a Sneak Attack that hits on the first round doubles its damage on a failed Constitution save
    //

    private sealed class PhysicalAttackBeforeHitConfirmedOnEnemyDeathStrike(FeatureDefinition featureDeathStrike)
        : IPhysicalAttackBeforeHitConfirmedOnEnemy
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
            var rulesetDefender = defender.RulesetCharacter;

            if (Gui.Battle is not { CurrentRound: <= 1 } ||
                rulesetAttacker == null ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetAttacker.GetSubclassLevel(CharacterClassDefinitions.Rogue, Name) < 17 ||
                !IsFinesseOrRanged(attackMode, rangedAttack) ||
                !Tabletop2024Context.IsSneakAttackValid(actionModifier, attacker, defender))
            {
                yield break;
            }

            var dc = 8 +
                     rulesetAttacker.TryGetProficiencyBonus() +
                     AttributeDefinitions.ComputeAbilityScoreModifier(
                         rulesetAttacker.TryGetAttributeValue(AttributeDefinitions.Dexterity));

            var outcome = rulesetDefender.MakeSimpleSavingThrow(AttributeDefinitions.Constitution, dc, featureDeathStrike);

            if (outcome is RollOutcome.Success or RollOutcome.CriticalSuccess)
            {
                yield break;
            }

            rulesetAttacker.LogCharacterUsedFeature(featureDeathStrike);
            actionModifier.AttackerDamageMultiplier *= 2;
        }

        private static bool IsFinesseOrRanged(RulesetAttackMode attackMode, bool rangedAttack)
        {
            return rangedAttack ||
                   (attackMode?.SourceDefinition is ItemDefinition { IsWeapon: true } item &&
                    item.WeaponDescription.WeaponTags.Contains(TagsDefinitions.WeaponTagFinesse));
        }
    }
}
