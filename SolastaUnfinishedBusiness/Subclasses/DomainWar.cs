using System.Collections;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterClassDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;

namespace SolastaUnfinishedBusiness.Subclasses;

[UsedImplicitly]
public sealed class DomainWar : AbstractSubclass
{
    internal const string Name = "DomainWar";

    private const int GuidedStrikeBonus = 10;

    public DomainWar()
    {
        var divinePowerPrefix = Gui.Localize("Feature/&ClericChannelDivinityTitle") + ": ";

        // War Domain Spells (2024 Player's Handbook)
        // Steel Wind Strike is the mod's Steel Whirlwind spell

        var autoPreparedSpellsDomainWar = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation("ExpandedSpells", Category.Feature)
            .SetAutoTag("Domain")
            .SetPreparedSpellGroups(
                BuildSpellGroup(3, GuidingBolt, MagicWeapon, ShieldOfFaith, SpiritualWeapon),
                BuildSpellGroup(5, SpellsContext.CrusadersMantle, SpiritGuardians),
                BuildSpellGroup(7, FireShield, FreedomOfMovement),
                BuildSpellGroup(9, HoldMonster, SpellsContext.SteelWhirlwind))
            .SetSpellcastingClass(Cleric)
            .AddToDB();

        // War Priest: a bonus action weapon attack, a number of times equal to the Wisdom modifier

        var additionalActionWarPriest = FeatureDefinitionAdditionalActionBuilder
            .Create($"AdditionalAction{Name}WarPriest")
            .SetGuiPresentationNoContent(true)
            .SetActionType(ActionDefinitions.ActionType.Bonus)
            .SetRestrictedActions(ActionDefinitions.Id.AttackMain)
            .SetMaxAttacksNumber(1)
            .AddToDB();

        var conditionWarPriest = ConditionDefinitionBuilder
            .Create($"Condition{Name}WarPriest")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(additionalActionWarPriest)
            .AddToDB();

        var powerWarPriest = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}WarPriest")
            .SetGuiPresentation(Category.Feature, PowerDomainBattleDecisiveStrike)
            .SetUsesAbilityBonus(ActivationTime.BonusAction, RechargeRate.ShortRest, AttributeDefinitions.Wisdom)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionWarPriest))
                    .SetParticleEffectParameters(PowerDomainBattleHeraldOfBattle)
                    .Build())
            .AddToDB();

        // Channel Divinity: Guided Strike

        var powerGuidedStrike = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}GuidedStrike")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.ChannelDivinity)
            .SetShowCasting(false)
            .AddToDB();

        powerGuidedStrike.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new TryAlterOutcomeAttackGuidedStrike(powerGuidedStrike));

        var featureSetGuidedStrike = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}GuidedStrike")
            .SetGuiPresentation(
                divinePowerPrefix + powerGuidedStrike.FormatTitle(), powerGuidedStrike.FormatDescription())
            .AddFeatureSet(powerGuidedStrike)
            .AddToDB();

        // LEVEL 06 - War God's Blessing: Shield of Faith or Spiritual Weapon for a Channel Divinity use,
        // no Concentration, lasts 1 minute

        var powerShieldOfFaith = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}WarGodsBlessingShieldOfFaith")
            .SetGuiPresentation(ShieldOfFaith.GuiPresentation)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.ChannelDivinity)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(ShieldOfFaith)
                    .SetDurationData(DurationType.Minute, 1)
                    .Build())
            .AddToDB();

        var powerSpiritualWeapon = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}WarGodsBlessingSpiritualWeapon")
            .SetGuiPresentation(SpiritualWeapon.GuiPresentation)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.ChannelDivinity)
            .SetUseSpellAttack()
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(SpiritualWeapon)
                    .SetDurationData(DurationType.Minute, 1)
                    .Build())
            .AddToDB();

        var featureSetWarGodsBlessing = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}WarGodsBlessing")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerShieldOfFaith, powerSpiritualWeapon)
            .AddToDB();

        // LEVEL 17 - Avatar of Battle

        var featureSetAvatarOfBattle = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}AvatarOfBattle")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                FeatureDefinitionDamageAffinitys.DamageAffinityBludgeoningResistanceTrue,
                FeatureDefinitionDamageAffinitys.DamageAffinityPiercingResistanceTrue,
                FeatureDefinitionDamageAffinitys.DamageAffinitySlashingResistanceTrue)
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.DomainWar, 256))
            .AddFeaturesAtLevel(1, autoPreparedSpellsDomainWar, powerWarPriest)
            .AddFeaturesAtLevel(2, featureSetGuidedStrike)
            .AddFeaturesAtLevel(6, featureSetWarGodsBlessing)
            .AddFeaturesAtLevel(10, PowerClericDivineInterventionPaladin)
            .AddFeaturesAtLevel(17, featureSetAvatarOfBattle)
            .AddFeaturesAtLevel(20, Level20SubclassesContext.PowerClericDivineInterventionImprovementPaladin)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => Cleric;

    internal override CharacterSubclassDefinition Subclass { get; }

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override FeatureDefinitionSubclassChoice SubclassChoice { get; }

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition => DeityDefinitions.Einar;

    //
    // Guided Strike
    //

    private sealed class TryAlterOutcomeAttackGuidedStrike(FeatureDefinitionPower powerGuidedStrike)
        : ITryAlterOutcomeAttack
    {
        private const string GuidedStrike = "GuidedStrike";

        // anything that changes attack rolls
        public int HandlerPriority => -10;

        public IEnumerator OnTryAlterOutcomeAttack(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            ActionModifier actionModifier,
            RulesetAttackMode attackMode,
            RulesetEffect rulesetEffect)
        {
            var rulesetHelper = helper.RulesetCharacter;

            // you, or a creature on your side within 30 feet, misses (a natural 1 can't be saved)
            if (action.AttackRollOutcome != RollOutcome.Failure ||
                action.AttackSuccessDelta + GuidedStrikeBonus < 0 ||
                rulesetHelper is not { IsDeadOrDyingOrUnconscious: false } ||
                helper.IsOppositeSide(attacker.Side) ||
                (helper != attacker &&
                 (!helper.CanReact() ||
                  !helper.IsWithinRange(attacker, 6) ||
                  !helper.CanPerceiveTarget(attacker))))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerGuidedStrike, rulesetHelper);

            if (rulesetHelper.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            // any reaction within an attack flow must use the attacker as waiter
            yield return helper.MyReactToDoNothing(
                helper == attacker ? ExtraActionId.DoNothingFree : ExtraActionId.DoNothingReaction,
                attacker,
                GuidedStrike,
                "CustomReactionGuidedStrikeDescription".Formatted(
                    Category.Reaction, attacker.Name, defender.Name, GuidedStrikeBonus.ToString()),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                rulesetHelper.UpdateUsageForPower(powerGuidedStrike, 1);

                actionModifier.AttacktoHitTrends.Add(
                    new TrendInfo(GuidedStrikeBonus, FeatureSourceType.Power, powerGuidedStrike.Name, null));

                action.AttackSuccessDelta += GuidedStrikeBonus;
                actionModifier.AttackRollModifier += GuidedStrikeBonus;
                action.AttackRollOutcome = RollOutcome.Success;

                rulesetHelper.LogCharacterUsedFeature(
                    powerGuidedStrike,
                    "Feedback/&GuidedStrikeToHitRoll",
                    extra: [(ConsoleStyleDuplet.ParameterType.Positive, GuidedStrikeBonus.ToString())]);
            }
        }
    }
}
