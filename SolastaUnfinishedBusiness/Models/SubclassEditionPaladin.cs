using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Oath of Devotion features that the 2014 version doesn't have
//
// Smite of Protection: every ally gets a marker until the start of your next turn, and the Half Cover applies only
// while that ally is inside your Aura of Protection (IModifyCoverType, evaluated on every attack).
// Deviation: the Holy Nimbus damage (Charisma modifier plus Proficiency Bonus) is read when you activate it, because
// the engine stores the recurring effect description when the power is used.
internal static class SubclassEditionPaladin
{
    private const string SmiteOfProtectionName = "FeatureOathOfDevotionSmiteOfProtection2024";

    // level 15: whenever you cast Divine Smite, you and your allies have Half Cover while in your Aura of Protection
    internal static FeatureDefinition BuildSmiteOfProtection()
    {
        // the cover applies only while the character is inside the Aura of Protection of the Paladin who cast the smite
        var coverFeature = FeatureDefinitionBuilder
            .Create("FeatureOathOfDevotionSmiteOfProtectionCover2024")
            .SetGuiPresentation(SmiteOfProtectionName, Category.Feature)
            .AddToDB();

        coverFeature.AddCustomSubFeatures(new ModifyCoverTypeSmiteOfProtection("ConditionOathOfDevotionSmiteOfProtection2024"));

        var condition = ConditionDefinitionBuilder
            .Create("ConditionOathOfDevotionSmiteOfProtection2024")
            .SetGuiPresentation(SmiteOfProtectionName, Category.Feature, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetSpecialDuration(DurationType.Round, 1, (TurnOccurenceType)ExtraTurnOccurenceType.StartOfSourceTurn)
            .SetFeatures(coverFeature)
            .AddToDB();

        var feature = FeatureDefinitionBuilder
            .Create(SmiteOfProtectionName)
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new MagicEffectFinishedByMeSmiteOfProtection(condition));

        return feature;
    }

    private sealed class ModifyCoverTypeSmiteOfProtection(string conditionName) : IModifyCoverType
    {
        public void ModifyCoverType(
            GameLocationCharacter attacker,
            TA.int3 attackerPosition,
            GameLocationCharacter defender,
            TA.int3 defenderPosition,
            ActionModifier attackModifier,
            ref CoverType bestCoverType,
            bool ignoreCoverFromCharacters)
        {
            if (bestCoverType >= CoverType.Half ||
                defender.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } rulesetDefender)
            {
                return;
            }

            foreach (var activeCondition in rulesetDefender.AllConditions.Where(x => x.ConditionDefinition.Name == conditionName))
            {
                if (!RulesetEntity.TryGetEntity<RulesetCharacter>(activeCondition.SourceGuid, out var rulesetSource) ||
                    rulesetSource.IsDeadOrDyingOrUnconscious)
                {
                    continue;
                }

                var source = GameLocationCharacter.GetFromActor(rulesetSource);

                // the Aura of Protection is 10 feet and 30 feet from level 18
                var range = rulesetSource.GetClassLevel(CharacterClassDefinitions.Paladin) >= 18 ? 6 : 2;

                if (source == null || !defender.IsWithinRange(source, range))
                {
                    continue;
                }

                bestCoverType = CoverType.Half;

                return;
            }
        }
    }

    private sealed class MagicEffectFinishedByMeSmiteOfProtection(ConditionDefinition condition)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetAttacker = attacker.RulesetCharacter;

            if (Gui.Battle == null ||
                action.ActionParams.RulesetEffect is not RulesetEffectSpell rulesetEffectSpell ||
                rulesetEffectSpell.SpellDefinition != Tabletop2024Context.DivineSmiteSpell ||
                rulesetAttacker is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            // every ally gets the marker: ModifyCoverTypeSmiteOfProtection grants the cover only while the ally is
            // inside the Aura of Protection, so allies that enter or leave the aura are handled
            var recipients = Gui.Battle
                .GetContenders(attacker, isOppositeSide: false, excludeSelf: false)
                .ToList();

            if (!recipients.Contains(attacker))
            {
                recipients.Add(attacker);
            }

            foreach (var rulesetRecipient in recipients
                         .Select(x => x.RulesetCharacter)
                         .Where(x => x is { IsDeadOrDyingOrUnconscious: false }))
            {
                rulesetRecipient.InflictCondition(
                    condition.Name,
                    DurationType.Round,
                    1,
                    (TurnOccurenceType)ExtraTurnOccurenceType.StartOfSourceTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetAttacker.guid,
                    rulesetAttacker.CurrentFaction.Name,
                    1,
                    condition.Name,
                    0,
                    0,
                    0);
            }
        }
    }

    //
    // Holy Nimbus (2024): the level 20 feature the mod adds in Level20SubclassesContext. A Bonus Action, 10 minutes,
    // enemies that start their turn in the aura take Radiant damage equal to your Charisma modifier plus your
    // Proficiency Bonus, Advantage on the saving throws that a Fiend or an Undead forces on you, and the use is
    // restored by expending a level 5 spell slot.
    //

    internal static void RegisterHolyNimbus2024(
        FeatureDefinitionPower power2014, FeatureDefinitionPower powerLight2014)
    {
        const string Name = "OathOfDevotionHolyNimbus2024";

        var lightSourceForm = powerLight2014.EffectDescription.GetFirstFormOfType(EffectForm.EffectFormType.LightSource);

        var powerLight = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}Light")
            .SetGuiPresentationNoContent(true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetLightSourceForm(
                                LightSourceType.Basic, 6, 6,
                                lightSourceForm.lightSourceForm.color,
                                lightSourceForm.lightSourceForm.graphicsPrefabReference)
                            .Build())
                    .Build())
            .AddToDB();

        var savingThrowAffinity = FeatureDefinitionBuilder
            .Create($"SavingThrowAffinity{Name}")
            .SetGuiPresentation($"Condition{Name}", Category.Condition)
            .AddToDB();

        savingThrowAffinity.AddCustomSubFeatures(new ModifySavingThrowHolyNimbus2024(savingThrowAffinity));

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{Name}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionProtectedFromEnergyLightning)
            .SetPossessive()
            .SetFeatures(powerLight, savingThrowAffinity)
            .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}")
            .SetGuiPresentation(Category.Feature, PowerTraditionLightBlindingFlash)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(SpellDefinitions.Light)
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Sphere, 6)
                    .SetRecurrentEffect(
                        RecurrentEffect.OnActivation | RecurrentEffect.OnTurnStart | RecurrentEffect.OnEnter)
                    .ExcludeCaster()
                    .SetEffectForms(
                        EffectFormBuilder.DamageForm(DamageTypeRadiant, 0, DieType.D1, 1),
                        EffectFormBuilder.ConditionForm(
                            condition, ConditionForm.ConditionOperation.Add, true, true))
                    .SetParticleEffectParameters(PowerTraditionLightBlindingFlash)
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(
            new ModifyEffectDescriptionHolyNimbus2024(power),
            new PowerOrSpellFinishedByMeHolyNimbus2024(powerLight));

        var powerRestore = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}Restore")
            .SetGuiPresentation(Category.Feature, PowerTraditionLightBlindingFlash)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();

        powerRestore.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => CanRestore(c, power)),
            new PowerOrSpellFinishedByMeRestoreHolyNimbus2024(power));

        // a feature at level 20 of Oath of Devotion in 2014 and the 2024 ones in the 2024 modes
        void Apply(bool is2024)
        {
            CharacterSubclassDefinitions.OathOfDevotion.FeatureUnlocks.RemoveAll(x =>
                x.FeatureDefinition == power2014 ||
                x.FeatureDefinition == power ||
                x.FeatureDefinition == powerRestore);

            if (is2024)
            {
                CharacterSubclassDefinitions.OathOfDevotion.FeatureUnlocks.Add(
                    new FeatureUnlockByLevel(power, 20));
                CharacterSubclassDefinitions.OathOfDevotion.FeatureUnlocks.Add(
                    new FeatureUnlockByLevel(powerRestore, 20));
            }
            else
            {
                CharacterSubclassDefinitions.OathOfDevotion.FeatureUnlocks.Add(
                    new FeatureUnlockByLevel(power2014, 20));
            }
        }

        SubclassEditionContext.RegisterSwappableSubclass("OathOfDevotionHolyNimbus", Apply);
        Apply(SubclassEditionContext.Uses2024);
    }

    private static bool CanRestore(RulesetCharacter character, FeatureDefinitionPower power)
    {
        if (character.GetRemainingUsesOfPower(PowerProvider.Get(power, character)) > 0)
        {
            return false;
        }

        var repertoire = character.GetClassSpellRepertoire(CharacterClassDefinitions.Paladin);

        if (repertoire == null)
        {
            return false;
        }

        repertoire.GetSlotsNumber(5, out var remaining, out _);

        return remaining > 0;
    }

    private sealed class PowerOrSpellFinishedByMeRestoreHolyNimbus2024(FeatureDefinitionPower power)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var character = action.ActingCharacter.RulesetCharacter;
            var repertoire = character.GetClassSpellRepertoire(CharacterClassDefinitions.Paladin);

            if (repertoire == null)
            {
                yield break;
            }

            repertoire.SpendSpellSlot(5);
            character.UpdateUsageForPower(power, -1);
        }
    }

    private sealed class PowerOrSpellFinishedByMeHolyNimbus2024(FeatureDefinitionPower powerLight)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var character = action.ActingCharacter;
            var rulesetCharacter = character.RulesetCharacter;
            var usablePower = PowerProvider.Get(powerLight, rulesetCharacter);

            character.MyExecuteActionPowerNoCost(usablePower, character);

            yield break;
        }
    }

    private sealed class ModifyEffectDescriptionHolyNimbus2024(FeatureDefinitionPower power) : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition == power;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var charisma = character.TryGetAttributeValue(AttributeDefinitions.Charisma);
            var chaMod = AttributeDefinitions.ComputeAbilityScoreModifier(charisma);
            var pb = character.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus);

            foreach (var damageForm in effectDescription.EffectForms
                         .Where(x => x.FormType == EffectForm.EffectFormType.Damage)
                         .Select(x => x.DamageForm))
            {
                damageForm.BonusDamage = chaMod + pb;
            }

            return effectDescription;
        }
    }

    // Holy Ward: Advantage on any saving throw you are forced to make by a Fiend or an Undead
    private sealed class ModifySavingThrowHolyNimbus2024(FeatureDefinition featureDefinition)
        : IRollSavingThrowInitiated
    {
        public void OnSavingThrowInitiated(
            RulesetActor rulesetActorCaster,
            RulesetActor rulesetActorDefender,
            ref int saveBonus,
            ref string abilityScoreName,
            BaseDefinition sourceDefinition,
            List<TrendInfo> modifierTrends,
            List<TrendInfo> advantageTrends,
            ref int rollModifier,
            ref int saveDC,
            ref bool hasHitVisual,
            RollOutcome outcome,
            int outcomeDelta,
            List<EffectForm> effectForms)
        {
            if (rulesetActorCaster is RulesetCharacterMonster { CharacterFamily: "Fiend" or "Undead" })
            {
                advantageTrends.Add(
                    new TrendInfo(1, FeatureSourceType.CharacterFeature, featureDefinition.Name, featureDefinition));
            }
        }
    }
}
