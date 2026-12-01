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
public sealed class DomainShadow : AbstractSubclass
{
    internal const string Name = "DomainShadow";

    private static readonly string[] AllDamageTypes =
    [
        DamageTypeAcid, DamageTypeBludgeoning, DamageTypeCold, DamageTypeFire, DamageTypeForce,
        DamageTypeLightning, DamageTypeNecrotic, DamageTypePiercing, DamageTypePoison, DamageTypePsychic,
        DamageTypeRadiant, DamageTypeSlashing, DamageTypeThunder
    ];

    public DomainShadow()
    {
        var divinePowerPrefix = Gui.Localize("Feature/&ClericChannelDivinityTitle") + ": ";

        // LEVEL 03 - Shadow Spells

        // the mod has no Crown of Madness, Shadow Word: Pain, Psychic Horror or Void Eruption spell, so the closest
        // existing spells stand in for them: Hold Person, Ray of Enfeeblement, Phantasmal Killer and Circle of Death.
        // Mind Spike is a cantrip in this mod, so it's a bonus cantrip.
        var autoPreparedSpellsDomainShadow = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation("ExpandedSpells", Category.Feature)
            .SetAutoTag("Domain")
            .SetPreparedSpellGroups(
                BuildSpellGroup(1, SpellsContext.DissonantWhispers, HoldPerson, RayOfEnfeeblement),
                BuildSpellGroup(3, SpellsContext.DissonantWhispers, HoldPerson, RayOfEnfeeblement),
                BuildSpellGroup(5, SpellsContext.SummonUndead, VampiricTouch),
                BuildSpellGroup(7, BlackTentacles, PhantasmalKiller),
                BuildSpellGroup(9, DominatePerson, CircleOfDeath))
            .SetSpellcastingClass(Cleric)
            .AddToDB();

        var bonusCantripDomainShadow = FeatureDefinitionBonusCantripsBuilder
            .Create($"BonusCantrip{Name}")
            .SetGuiPresentation(Category.Feature)
            .SetBonusCantrips(SpellsContext.MindSpike)
            .AddToDB();

        // LEVEL 03 - Shadowform

        var featureVoidEmpowerment = FeatureDefinitionBuilder
            .Create($"Feature{Name}VoidEmpowerment")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var featureVampiricEmbrace = FeatureDefinitionBuilder
            .Create($"Feature{Name}VampiricEmbrace")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var conditionShadowform = ConditionDefinitionBuilder
            .Create($"Condition{Name}Shadowform")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionInvisible)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionActionAffinityBuilder
                    .Create($"ActionAffinity{Name}ShadowStealth")
                    .SetGuiPresentation($"Condition{Name}Shadowform", Category.Condition, Gui.NoLocalization)
                    .SetAuthorizedActions(ActionDefinitions.Id.HideBonus)
                    .AddToDB(),
                featureVoidEmpowerment)
            .AddToDB();

        conditionShadowform.AddCustomSubFeatures(
            new CustomBehaviorVoidEmpowerment(conditionShadowform, featureVoidEmpowerment, featureVampiricEmbrace));

        var powerShadowform = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}Shadowform")
            .SetGuiPresentation(Category.Feature, PowerDomainOblivionMarkOfFate)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.ChannelDivinity)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionShadowform))
                    .SetParticleEffectParameters(PowerDomainOblivionMarkOfFate)
                    .Build())
            .AddToDB();

        var featureSetShadowform = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}Shadowform")
            .SetGuiPresentation(
                divinePowerPrefix + powerShadowform.FormatTitle(), powerShadowform.FormatDescription())
            .AddFeatureSet(powerShadowform)
            .AddToDB();

        // LEVEL 03 - Devouring Plague

        var powerDevouringPlague = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}DevouringPlague")
            .SetGuiPresentation(Category.Feature, PowerDomainOblivionMarkOfFate)
            .SetUsesAbilityBonus(ActivationTime.BonusAction, RechargeRate.LongRest, AttributeDefinitions.Wisdom)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Instantaneous)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder.DamageForm(
                            DamageTypeNecrotic, 1, DieType.D10,
                            healFromInflictedDamage: HealFromInflictedDamage.Full))
                    .SetParticleEffectParameters(VampiricTouch)
                    .Build())
            .AddToDB();

        // LEVEL 06 - Dispersion

        var damageAffinities = AllDamageTypes
            .Select(x => (FeatureDefinition)FeatureDefinitionDamageAffinityBuilder
                .Create($"DamageAffinity{Name}Dispersion{x}")
                .SetGuiPresentation($"Condition{Name}Dispersion", Category.Condition, Gui.NoLocalization)
                .SetDamageType(x)
                .SetDamageAffinityType(DamageAffinityType.Resistance)
                .AddToDB())
            .ToList();

        damageAffinities.Add(GetDefinition<FeatureDefinitionActionAffinity>("ActionAffinityConditionIncapacitated"));
        damageAffinities.Add(FeatureDefinitionMoveModes.MoveModeFly8);

        var conditionDispersion = ConditionDefinitionBuilder
            .Create($"Condition{Name}Dispersion")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionFlying)
            .SetPossessive()
            .SetFeatures([.. damageAffinities])
            .AddToDB();

        var powerDispersion = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}Dispersion")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.Reaction, RechargeRate.ShortRest)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionDispersion))
                    .SetParticleEffectParameters(PowerDomainOblivionMarkOfFate)
                    .Build())
            .AddToDB();

        powerDispersion.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new TryAlterOutcomeAttackDispersion(powerDispersion));

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.DomainShadow, 256))
            .AddFeaturesAtLevel(1, autoPreparedSpellsDomainShadow, bonusCantripDomainShadow)
            .AddFeaturesAtLevel(2, featureSetShadowform, powerDevouringPlague)
            .AddFeaturesAtLevel(6, powerDispersion)
            .AddFeaturesAtLevel(10, PowerClericDivineInterventionCleric)
            .AddFeaturesAtLevel(17, featureVampiricEmbrace)
            .AddFeaturesAtLevel(20, Level20SubclassesContext.PowerClericDivineInterventionImprovementCleric)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => Cleric;

    internal override CharacterSubclassDefinition Subclass { get; }

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override FeatureDefinitionSubclassChoice SubclassChoice { get; }

    internal override DeityDefinition DeityDefinition => DeityDefinitions.Maraike;

    //
    // Void Empowerment / Vampiric Embrace
    //

    private sealed class CustomBehaviorVoidEmpowerment(
        ConditionDefinition conditionShadowform,
        FeatureDefinition featureVoidEmpowerment,
        FeatureDefinition featureVampiricEmbrace) : IMagicEffectBeforeHitConfirmedOnEnemy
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

            // only spells cast with a spell slot, once per cast
            if (rulesetEffect is not RulesetEffectSpell { SlotLevel: > 0 } || !firstTarget || rulesetAttacker == null)
            {
                yield break;
            }

            var damageForms = actualEffectForms
                .Where(x => x.FormType == EffectForm.EffectFormType.Damage)
                .ToList();

            // dealing Radiant damage ends Shadowform
            if (damageForms.Any(x => x.DamageForm.DamageType == DamageTypeRadiant))
            {
                if (rulesetAttacker.TryGetConditionOfCategoryAndType(
                        AttributeDefinitions.TagEffect, conditionShadowform.Name, out var activeCondition))
                {
                    rulesetAttacker.RemoveCondition(activeCondition);
                }

                yield break;
            }

            var damageForm = damageForms.FirstOrDefault(x =>
                x.DamageForm.DamageType is DamageTypePsychic or DamageTypeNecrotic);

            if (damageForm == null)
            {
                yield break;
            }

            var roll = rulesetAttacker.RollDie(DieType.D6, RollContext.None, false, AdvantageType.None, out _, out _);
            var extraForm = EffectFormBuilder.DamageForm(damageForm.DamageForm.DamageType, 0, DieType.D1, roll);

            extraForm.savingThrowAffinity = damageForm.SavingThrowAffinity;
            actualEffectForms.Add(extraForm);
            rulesetAttacker.LogCharacterUsedFeature(featureVoidEmpowerment);

            // Vampiric Embrace
            if ((rulesetAttacker.GetOriginalHero()?.GetClassLevel(Cleric) ?? 0) < 17)
            {
                yield break;
            }

            var ally = ServiceRepository.GetService<IGameLocationCharacterService>().PartyCharacters
                .Where(x => x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } && attacker.IsWithinRange(x, 6))
                .OrderBy(x => (float)x.RulesetCharacter.CurrentHitPoints /
                              x.RulesetCharacter.TryGetAttributeValue(AttributeDefinitions.HitPoints))
                .FirstOrDefault();

            if (ally == null)
            {
                yield break;
            }

            ally.RulesetCharacter.ReceiveHealing(roll, true, rulesetAttacker.Guid);
            rulesetAttacker.LogCharacterUsedFeature(featureVampiricEmbrace);
        }
    }

    //
    // Dispersion
    //

    private sealed class TryAlterOutcomeAttackDispersion(FeatureDefinitionPower powerDispersion)
        : ITryAlterOutcomeAttack
    {
        private const string Dispersion = "Dispersion";

        // before anything that reduces damage
        public int HandlerPriority => 20;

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
            var usablePower = PowerProvider.Get(powerDispersion, rulesetHelper);

            if (action.AttackRollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                helper != defender ||
                !helper.CanReact() ||
                rulesetHelper.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            yield return helper.MyReactToUsePower(
                ActionDefinitions.Id.PowerReaction,
                usablePower,
                [defender],
                attacker,
                Dispersion,
                $"UsePower{Dispersion}Description".Formatted(Category.Reaction, attacker.Name),
                () => { },
                battleManager: battleManager);
        }
    }
}
