using System.Collections;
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
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Oath of Devotion features that the 2014 version doesn't have: Smite of Protection (15) and the 2024
// Holy Nimbus (20).
//
// Deviations: Half Cover is the game's permanent half cover rule, applied to every ally in the aura (including the
// Paladin) until the start of the Paladin's next turn. Smite of Protection triggers after the Divine Smite spell (2024
// smite setting) or after a hit that spent a spell slot (2014 smite). Holy Nimbus is "ending it" by letting the 10
// minutes run out or the Paladin falling unconscious.
internal static class SubclassEditionPaladin
{
    private const string Name = "OathOfDevotion";

    internal static FeatureDefinition FeatureSmiteOfProtection;
    internal static FeatureDefinition FeatureHolyNimbus2024;
    internal static FeatureDefinition FeatureHolyNimbusRestore2024;

    private static FeatureDefinitionPower _powerSmiteOfProtectionAura;

    // total spell slots used by an attacker when its attack started, to notice that a 2014 Divine Smite was spent
    private static readonly Dictionary<ulong, int> SlotsAtAttackStart = [];

    internal static void Build()
    {
        BuildSmiteOfProtection();
        BuildHolyNimbus();
    }

    //
    // Smite of Protection
    //

    private static void BuildSmiteOfProtection()
    {
        var combatAffinityHalfCover = FeatureDefinitionCombatAffinityBuilder
            .Create($"CombatAffinity{Name}SmiteOfProtection")
            .SetGuiPresentation($"Power{Name}SmiteOfProtection", Category.Feature, "UI/&HasHalfCover")
            .SetPermanentCover(CoverType.Half)
            .AddToDB();

        var conditionSmiteOfProtection = ConditionDefinitionBuilder
            .Create($"Condition{Name}SmiteOfProtection")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetFeatures(combatAffinityHalfCover)
            .SetSpecialDuration(DurationType.Round, 1, (TurnOccurenceType)ExtraTurnOccurenceType.StartOfSourceTurn)
            .AddToDB();

        _powerSmiteOfProtectionAura = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}SmiteOfProtectionAura")
            .SetGuiPresentationNoContent(true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, (TurnOccurenceType)ExtraTurnOccurenceType.StartOfSourceTurn)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Sphere, 2)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionSmiteOfProtection))
                    .SetParticleEffectParameters(FeatureDefinitionPowers.PowerOathOfDevotionAuraDevotion)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        _powerSmiteOfProtectionAura.AddCustomSubFeatures(new ModifyEffectDescriptionAuraRadius(_powerSmiteOfProtectionAura));

        var featureSmite = FeatureDefinitionBuilder
            .Create($"Feature{Name}SmiteOfProtectionTrigger")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new SmiteWatcher(_powerSmiteOfProtectionAura))
            .AddToDB();

        FeatureSmiteOfProtection = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}SmiteOfProtection")
            .SetGuiPresentation($"Power{Name}SmiteOfProtection", Category.Feature)
            .SetFeatureSet(featureSmite, _powerSmiteOfProtectionAura)
            .AddToDB();
    }

    //
    // Holy Nimbus (2024)
    //

    private static void BuildHolyNimbus()
    {
        var lightSourceForm = Light.EffectDescription.GetFirstFormOfType(EffectForm.EffectFormType.LightSource);

        // Sunlight in the aura, centered on the Paladin
        var powerHolyNimbusLight = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}HolyNimbus2024Light")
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
                                LightSourceType.Sun, 6, 6,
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
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var savingThrowAffinityHolyWard = FeatureDefinitionBuilder
            .Create($"SavingThrowAffinity{Name}HolyNimbus2024")
            .SetGuiPresentation($"Condition{Name}HolyNimbus2024", Category.Condition)
            .AddToDB();

        savingThrowAffinityHolyWard.AddCustomSubFeatures(new HolyWard(savingThrowAffinityHolyWard));

        var conditionHolyNimbus = ConditionDefinitionBuilder
            .Create($"Condition{Name}HolyNimbus2024")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionProtectedFromEnergyLightning)
            .SetPossessive()
            .SetFeatures(savingThrowAffinityHolyWard, powerHolyNimbusLight)
            .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
            .AddToDB();

        var powerHolyNimbus = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}HolyNimbus2024")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerTraditionLightBlindingFlash)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Sphere, 2)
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
                            conditionHolyNimbus, ConditionForm.ConditionOperation.Add, true, true))
                    .SetParticleEffectParameters(FeatureDefinitionPowers.PowerTraditionLightBlindingFlash)
                    .Build())
            .AddToDB();

        powerHolyNimbus.AddCustomSubFeatures(
            new ModifyEffectDescriptionHolyNimbus(powerHolyNimbus),
            new PowerOrSpellFinishedByMeHolyNimbus(powerHolyNimbusLight));

        var powerHolyNimbusRestore = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}HolyNimbus2024Restore")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerTraditionLightBlindingFlash)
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
        powerHolyNimbusRestore.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => CanRestoreHolyNimbus(c, powerHolyNimbus)),
            new PowerOrSpellFinishedByMeRestoreHolyNimbus(powerHolyNimbus));

        FeatureHolyNimbus2024 = powerHolyNimbus;
        FeatureHolyNimbusRestore2024 = powerHolyNimbusRestore;
    }

    private sealed class PowerOrSpellFinishedByMeHolyNimbus(FeatureDefinitionPower powerLight)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var character = action.ActingCharacter;
            var usablePower = PowerProvider.Get(powerLight, character.RulesetCharacter);

            character.MyExecuteActionPowerNoCost(usablePower, character);

            yield break;
        }
    }

    private static bool CanRestoreHolyNimbus(RulesetCharacter character, FeatureDefinitionPower power)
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
    private sealed class PowerOrSpellFinishedByMeRestoreHolyNimbus(FeatureDefinitionPower power)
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
    // Radiant damage equal to Charisma modifier plus Proficiency Bonus, and the aura radius grows at level 18
    private sealed class ModifyEffectDescriptionHolyNimbus(FeatureDefinitionPower power) : IModifyEffectDescription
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

            var damageForm = effectDescription.FindFirstDamageForm();

            if (damageForm != null)
            {
                damageForm.BonusDamage =
                    AttributeDefinitions.ComputeAbilityScoreModifier(
                        character.TryGetAttributeValue(AttributeDefinitions.Charisma)) +
                    character.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus);
            }

            effectDescription.targetParameter = character.GetClassLevel(CharacterClassDefinitions.Paladin) >= 18 ? 3 : 2;

            return effectDescription;
        }
    }

    // Holy Ward: Advantage on any saving throw you are forced to make by a Fiend or an Undead
    private sealed class ModifySavingThrowHolyNimbus2024(FeatureDefinition featureDefinition)
        : IRollSavingThrowInitiated
    private sealed class ModifyEffectDescriptionAuraRadius(FeatureDefinitionPower power) : IModifyEffectDescription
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
            effectDescription.targetParameter = character.GetClassLevel(CharacterClassDefinitions.Paladin) >= 18 ? 3 : 2;

            return effectDescription;
        }
    }

    // Holy Ward: Advantage on any saving throw forced by a Fiend or an Undead
    private sealed class HolyWard(FeatureDefinition featureDefinition) : IRollSavingThrowInitiated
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

    //
    // Smite of Protection trigger: the Divine Smite spell (2024 smite) or a hit that spent a spell slot (2014 smite)
    //

    private sealed class SmiteWatcher(FeatureDefinitionPower powerAura)
        : IPowerOrSpellFinishedByMe, IPhysicalAttackInitiatedByMe, IPhysicalAttackFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (baseDefinition != Tabletop2024Context.DivineSmiteSpell)
            {
                yield break;
            }

            ApplyAura(action.ActingCharacter);
        }

        public IEnumerator OnPhysicalAttackInitiatedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier attackModifier,
            RulesetAttackMode attackMode)
        {
            SlotsAtAttackStart[attacker.Guid] = CountUsedSlots(attacker.RulesetCharacter);

            yield break;
        }

        public IEnumerator OnPhysicalAttackFinishedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            if (Main.Settings.EnablePaladinSmite2024 ||
                rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                !SlotsAtAttackStart.TryGetValue(attacker.Guid, out var before) ||
                CountUsedSlots(attacker.RulesetCharacter) <= before)
            {
                yield break;
            }

            ApplyAura(attacker);
        }

        private void ApplyAura(GameLocationCharacter paladin)
        {
            var usablePower = PowerProvider.Get(powerAura, paladin.RulesetCharacter);

            paladin.MyExecuteActionPowerNoCost(usablePower, paladin);
        }

        private static int CountUsedSlots(RulesetCharacter character)
        {
            return character.SpellRepertoires.Sum(repertoire =>
                repertoire.usedSpellsSlots.Values.Sum());
        }
    }
}
