using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Spells;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionAttributeModifiers;

namespace SolastaUnfinishedBusiness.Feats;

// feats from the D&D Beyond Drops: Tactical Combatant (July 2026), Infernal Pact and Infernal Bulwark (May 2026)
internal static class BeyondDropsFeats
{
    private const string PlanarPact = "PlanarPact";

    // swapped for a Truesight sense when the official obscurement rules are on, see LightingAndObscurementContext
    internal static FeatureDefinitionFeatureSet FeatureSetInfernalSight { get; private set; }

    internal static FeatureDefinitionSense SenseInfernalSightDarkvision { get; private set; }

    internal static FeatureDefinitionSense SenseInfernalSightTruesight { get; private set; }

    internal static void CreateFeats(List<FeatDefinition> feats)
    {
        var groupTacticalCombatant = BuildTacticalCombatant(feats);

        GroupFeats.FeatGroupDefenseCombat.AddFeats(groupTacticalCombatant);
        GroupFeats.FeatGroupMeleeCombat.AddFeats(groupTacticalCombatant);

        var groupInfernalPact = BuildInfernalPact(feats);

        GroupFeats.FeatGroupBodyResilience.AddFeats(groupInfernalPact);

        var groupInfernalBulwark = BuildInfernalBulwark(feats);

        GroupFeats.FeatGroupDefenseCombat.AddFeats(groupInfernalBulwark);
        GroupFeats.FeatGroupUnarmoredCombat.AddFeats(groupInfernalBulwark);
    }

    #region Tactical Combatant

    private static FeatDefinition BuildTacticalCombatant(List<FeatDefinition> feats)
    {
        const string NAME = "FeatTacticalCombatant";
        const string FAMILY = "TacticalCombatant";

        // both benefits are used once, and come back when rolling Initiative or finishing a Short or Long Rest
        var powerBufferingStrike = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}BufferingStrike")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.ShortRest)
            .SetShowCasting(false)
            .AddToDB();

        var powerHonedInstincts = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}HonedInstincts")
            .SetGuiPresentation(Category.Feature)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.ShortRest)
            .SetShowCasting(false)
            .AddToDB();

        powerBufferingStrike.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new RechargeOnInitiative(powerBufferingStrike, powerHonedInstincts),
            new BufferingStrikeBehavior(powerBufferingStrike));

        powerHonedInstincts.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new HonedInstinctsBehavior(powerHonedInstincts));

        var featStr = BuildTacticalCombatantVariant(
            $"{NAME}Str", FAMILY, AttributeDefinitions.Strength, AttributeModifierCreed_Of_Einar,
            powerBufferingStrike, powerHonedInstincts);
        var featDex = BuildTacticalCombatantVariant(
            $"{NAME}Dex", FAMILY, AttributeDefinitions.Dexterity, AttributeModifierCreed_Of_Misaye,
            powerBufferingStrike, powerHonedInstincts);

        feats.AddRange(featStr, featDex);

        return GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupTacticalCombatant", FAMILY, ValidatorsFeat.IsLevel4, featStr, featDex);
    }

    private static FeatDefinition BuildTacticalCombatantVariant(
        string name,
        string family,
        string abilityScore,
        FeatureDefinition abilityScoreIncrease,
        params FeatureDefinition[] features)
    {
        return FeatDefinitionWithPrerequisitesBuilder
            .Create(name)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(abilityScoreIncrease)
            .AddFeatures(features)
            .SetAbilityScorePrerequisite(abilityScore, 13)
            .SetValidators(ValidatorsFeat.IsLevel4)
            .SetFeatFamily(family)
            .AddToDB();
    }

    // gives back the uses of the given powers when the character rolls Initiative
    private sealed class RechargeOnInitiative(params FeatureDefinitionPower[] powers) : IInitiativeEndListener
    {
        public IEnumerator OnInitiativeEnded(GameLocationCharacter locationCharacter)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            if (rulesetCharacter == null)
            {
                yield break;
            }

            foreach (var usablePower in powers.Select(x => PowerProvider.Get(x, rulesetCharacter)))
            {
                var maxUses = rulesetCharacter.GetMaxUsesOfPower(usablePower);

                if (usablePower.remainingUses < maxUses)
                {
                    usablePower.remainingUses = maxUses;
                }
            }
        }
    }

    private sealed class BufferingStrikeBehavior(FeatureDefinitionPower powerBufferingStrike)
        : IModifyDiceRoll, IPhysicalAttackBeforeHitConfirmedOnEnemy, IPhysicalAttackFinishedByMe
    {
        // damage dice rolled by the attack in progress, by character
        private readonly Dictionary<ulong, int> _rolledDamage = new();

        public void BeforeRoll(
            RollContext rollContext,
            RulesetCharacter rulesetCharacter,
            ref DieType dieType,
            ref AdvantageType advantageType)
        {
            // empty
        }

        public void AfterRoll(
            DieType dieType,
            AdvantageType advantageType,
            RollContext rollContext,
            RulesetCharacter rulesetCharacter,
            ref int firstRoll,
            ref int secondRoll,
            ref int result)
        {
            if (rollContext != RollContext.AttackDamageValueRoll ||
                rulesetCharacter == null ||
                !_rolledDamage.ContainsKey(rulesetCharacter.guid))
            {
                return;
            }

            _rolledDamage[rulesetCharacter.guid] += result;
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
            // start counting right before the damage dice are rolled
            if (attacker.RulesetCharacter != null)
            {
                _rolledDamage[attacker.RulesetCharacter.guid] = 0;
            }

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
            var rulesetAttacker = attacker.RulesetCharacter;

            if (rulesetAttacker == null ||
                !_rolledDamage.TryGetValue(rulesetAttacker.guid, out var rolled))
            {
                yield break;
            }

            _rolledDamage.Remove(rulesetAttacker.guid);

            // only a weapon hit counts, not an unarmed strike
            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                rolled <= 0 ||
                attackMode?.SourceDefinition is not ItemDefinition { IsWeapon: true } ||
                ValidatorsWeapon.IsUnarmed(attackMode) ||
                rulesetAttacker.IsDeadOrDyingOrUnconscious ||
                // temporary hit points don't stack, so don't waste the use on a worse value
                rulesetAttacker.TemporaryHitPoints >= rolled)
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerBufferingStrike, rulesetAttacker);

            if (rulesetAttacker.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            yield return attacker.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                attacker,
                "BufferingStrike",
                Gui.Format("Reaction/&CustomReactionBufferingStrikeDescription", rolled.ToString()),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                usablePower.Consume();
                rulesetAttacker.ReceiveTemporaryHitPoints(
                    rolled, DurationType.UntilLongRest, 0, TurnOccurenceType.StartOfTurn, rulesetAttacker.guid);
                rulesetAttacker.LogCharacterUsedPower(
                    powerBufferingStrike,
                    "Feedback/&FeatTacticalCombatantBufferingStrike",
                    extra: [(ConsoleStyleDuplet.ParameterType.Positive, rolled.ToString())]);
            }
        }
    }

    private sealed class HonedInstinctsBehavior(FeatureDefinitionPower powerHonedInstincts)
        : ITryAlterOutcomeAttributeCheck
    {
        public IEnumerator OnTryAlterAttributeCheck(
            GameLocationBattleManager battleManager,
            int rawRoll,
            AbilityCheckData abilityCheckData,
            GameLocationCharacter defender,
            GameLocationCharacter helper)
        {
            var rulesetHelper = helper.RulesetCharacter;

            if (rawRoll == 0 ||
                helper != defender ||
                rulesetHelper == null ||
                abilityCheckData.AbilityCheckRollOutcome != RollOutcome.Failure ||
                // a d6 can't turn a failure that is worse than this into a success
                abilityCheckData.AbilityCheckSuccessDelta < -6)
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerHonedInstincts, rulesetHelper);

            if (rulesetHelper.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingFree,
                defender,
                "HonedInstincts",
                "CustomReactionHonedInstinctsDescription".Localized(Category.Reaction),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                usablePower.Consume();

                var dieRoll =
                    rulesetHelper.RollDie(DieType.D6, RollContext.None, false, AdvantageType.None, out _, out _);

                var abilityCheckModifier = abilityCheckData.AbilityCheckActionModifier;

                abilityCheckModifier.AbilityCheckModifierTrends.Add(
                    new TrendInfo(dieRoll, FeatureSourceType.CharacterFeature, powerHonedInstincts.Name,
                        powerHonedInstincts));

                abilityCheckModifier.AbilityCheckModifier += dieRoll;
                abilityCheckData.AbilityCheckSuccessDelta += dieRoll;

                if (abilityCheckData.AbilityCheckSuccessDelta >= 0)
                {
                    abilityCheckData.AbilityCheckRollOutcome = RollOutcome.Success;
                }

                rulesetHelper.LogCharacterUsedPower(
                    powerHonedInstincts,
                    abilityCheckData.AbilityCheckSuccessDelta >= 0
                        ? "Feedback/&FeatTacticalCombatantHonedInstinctsSuccess"
                        : "Feedback/&FeatTacticalCombatantHonedInstinctsFailure",
                    extra: [(ConsoleStyleDuplet.ParameterType.Positive, dieRoll.ToString())]);
            }
        }
    }

    #endregion

    #region Infernal Pact

    private static FeatDefinition BuildInfernalPact(List<FeatDefinition> feats)
    {
        const string NAME = "FeatInfernalPact";

        // Infernal Sight: Darkvision 30 ft that magical Darkness doesn't impede. By default the Devil's Sight
        // condition affinity makes the character immune to the blinding of the Darkness spell, and when the
        // official obscurement rules are on a 30 ft Truesight does the same job (see LightingAndObscurementContext)
        SenseInfernalSightDarkvision = FeatureDefinitionSenseBuilder
            .Create(FeatureDefinitionSenses.SenseDarkvision, "SenseFeatInfernalPactDarkvision30")
            .SetGuiPresentationNoContent(true)
            .SetSense(SenseMode.Type.Darkvision, 6, 3)
            .AddToDB();

        SenseInfernalSightTruesight = FeatureDefinitionSenseBuilder
            .Create(FeatureDefinitionSenses.SenseDarkvision, "SenseFeatInfernalPactTruesight30")
            .SetGuiPresentationNoContent(true)
            .SetSense(SenseMode.Type.Truesight, 6, 3)
            .AddToDB();

        FeatureSetInfernalSight = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{NAME}InfernalSight")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(
                SenseInfernalSightDarkvision,
                FeatureDefinitionConditionAffinitys.ConditionAffinityInvocationDevilsSight)
            .AddToDB();

        var proficiencySilverTongued = FeatureDefinitionProficiencyBuilder
            .Create($"Proficiency{NAME}SilverTongued")
            .SetGuiPresentation(Category.Feature)
            .SetProficiencies(ProficiencyType.Skill, SkillDefinitions.Deception)
            .AddToDB();

        var featFire = BuildInfernalPactVariant(
            $"{NAME}Fire", "Fire", FeatureDefinitionDamageAffinitys.DamageAffinityFireResistance,
            proficiencySilverTongued);
        var featPoison = BuildInfernalPactVariant(
            $"{NAME}Poison", "Poison", FeatureDefinitionDamageAffinitys.DamageAffinityPoisonResistance,
            proficiencySilverTongued);

        feats.AddRange(featFire, featPoison);

        // can't have another Planar Pact feat: the family tag is shared by every Planar Pact feat
        return GroupFeats.MakeGroup("FeatGroupInfernalPact", PlanarPact, featFire, featPoison);
    }

    private static FeatDefinition BuildInfernalPactVariant(
        string name,
        string damageType,
        FeatureDefinition resistance,
        FeatureDefinition proficiencySilverTongued)
    {
        var featureSetResistance = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{name}Resistance")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(resistance)
            .AddToDB();

        // the sight feature set is shared, the resistance is the choice
        return FeatDefinitionBuilder
            .Create(name)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(featureSetResistance, FeatureSetInfernalSight, proficiencySilverTongued)
            .SetFeatFamily(PlanarPact)
            .AddToDB();
    }

    #endregion

    #region Infernal Bulwark

    private static FeatDefinition BuildInfernalBulwark(List<FeatDefinition> feats)
    {
        const string NAME = "FeatInfernalBulwark";
        const string FAMILY = "InfernalBulwark";
        const string PROTECTION = "InfernalProtection";

        // Infernal Protection: Armor of Agathys always prepared to be cast with spell slots, and once per long rest
        // without a slot as its Fire damage, level 2 version
        var spellInfernal = SpellBuilders.BuildSkinOfRetributionInfernal();

        var autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{NAME}")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(ValidateRepertoireForAutoprepared.AnyClassOrSubclass)
            .SetPreparedSpellGroups(
                BuildSpellGroup(0, SpellsContext.SkinOfRetribution))
            .SetSpellcastingClass(null)
            .SetAutoTag(PROTECTION)
            .AddToDB();

        var castSpellAndInvocations = CasterFeats.MakeSpellFeatureAndInvocations(
            BuildSpellGroup(0, spellInfernal),
            PROTECTION,
            AttributeDefinitions.Charisma);

        FeatureDefinition[] infernalProtection = [autoPreparedSpells, .. castSpellAndInvocations];

        // Vengeful Surge: reaction after succeeding on a saving throw forced by a creature within 60 ft
        var powerVengefulSurge = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}VengefulSurge")
            .SetGuiPresentation(Category.Feature)
            .SetUsesProficiencyBonus(ActivationTime.NoCost)
            .SetShowCasting(false)
            .AddToDB();

        powerVengefulSurge.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new VengefulSurgeBehavior(powerVengefulSurge));

        var featCon = BuildInfernalBulwarkVariant(
            $"{NAME}Con", FAMILY, AttributeDefinitions.Constitution, AttributeModifierCreed_Of_Arun,
            powerVengefulSurge, infernalProtection);
        var featCha = BuildInfernalBulwarkVariant(
            $"{NAME}Cha", FAMILY, AttributeDefinitions.Charisma, AttributeModifierCreed_Of_Solasta,
            powerVengefulSurge, infernalProtection);

        feats.AddRange(featCon, featCha);

        return GroupFeats.MakeGroupWithPreRequisite(
            "FeatGroupInfernalBulwark",
            FAMILY,
            ValidateInfernalBulwark,
            featCon,
            featCha);
    }

    // level 4+ and an Infernal Pact feat
    private static (bool result, string output) ValidateInfernalBulwark(
        FeatDefinition feat, RulesetCharacterHero hero)
    {
        var level = ValidatorsFeat.IsLevel4(feat, hero);
        var pact = ValidatorsFeat.ValidateHasFeatOfFamily(PlanarPact, "Feat/&FeatGroupInfernalPactTitle")(feat, hero);

        return (level.result && pact.result, $"{level.output}\n{pact.output}");
    }

    private static FeatDefinition BuildInfernalBulwarkVariant(
        string name,
        string family,
        string abilityScore,
        FeatureDefinition abilityScoreIncrease,
        FeatureDefinition powerVengefulSurge,
        FeatureDefinition[] infernalProtection)
    {
        // Devil's Flesh: 10 + Dex + the increased ability while not wearing armor or wielding a Shield
        var attributeModifierDevilsFlesh = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifier{name}DevilsFlesh")
            .SetGuiPresentation("FeatInfernalBulwarkDevilsFlesh", Category.Feature)
            .SetSituationalContext(SituationalContext.NotWearingArmorOrMageArmorOrShield)
            .SetDexPlusAbilityScore(AttributeDefinitions.ArmorClass, abilityScore)
            .AddToDB();

        return FeatDefinitionWithPrerequisitesBuilder
            .Create(name)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(abilityScoreIncrease, attributeModifierDevilsFlesh, powerVengefulSurge)
            .AddFeatures(infernalProtection)
            .SetValidators(ValidateInfernalBulwark)
            .SetFeatFamily(family)
            .AddToDB();
    }

    private sealed class VengefulSurgeBehavior(FeatureDefinitionPower powerVengefulSurge) : ITryAlterOutcomeSavingThrow
    {
        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            var rulesetHelper = helper.RulesetCharacter;

            // the character itself must succeed on a save forced by a creature it can see within 60 ft
            if (attacker == null ||
                helper != defender ||
                rulesetHelper == null ||
                savingThrowData.SaveOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                !helper.IsOppositeSide(attacker.Side) ||
                attacker.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                !helper.CanReact() ||
                !helper.IsWithinRange(attacker, 12) ||
                !helper.CanPerceiveTarget(attacker))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerVengefulSurge, rulesetHelper);

            if (rulesetHelper.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            yield return helper.MyReactToSpendPower(
                usablePower,
                helper,
                "VengefulSurge",
                "SpendPowerVengefulSurgeDescription".Formatted(Category.Reaction, attacker.Name),
                ReactionValidated,
                battleManager);

            yield break;

            void ReactionValidated()
            {
                helper.SpendActionType(ActionDefinitions.ActionType.Reaction);

                var rulesetAttacker = attacker.RulesetCharacter;
                var rolls = new List<int>();
                var damageForm = new DamageForm
                {
                    DamageType = DamageTypeFire, DiceNumber = 1, DieType = DieType.D10
                };
                var damageRoll = rulesetHelper.RollDamage(damageForm, 0, false, 0, 0, 1, false, false, false, rolls);
                var applyFormsParams = new RulesetImplementationDefinitions.ApplyFormsParams
                {
                    sourceCharacter = rulesetHelper,
                    targetCharacter = rulesetAttacker,
                    position = attacker.LocationPosition
                };

                EffectHelpers.StartVisualEffect(
                    helper, attacker, SpellDefinitions.FireBolt, EffectHelpers.EffectType.Effect);
                rulesetHelper.LogCharacterUsedPower(
                    powerVengefulSurge,
                    "Feedback/&FeatInfernalBulwarkVengefulSurge",
                    extra:
                    [
                        (ConsoleStyleDuplet.ParameterType.Player, attacker.Name),
                        (ConsoleStyleDuplet.ParameterType.Negative, damageRoll.ToString())
                    ]);

                RulesetActor.InflictDamage(
                    damageRoll,
                    damageForm,
                    damageForm.DamageType,
                    applyFormsParams,
                    rulesetAttacker,
                    false,
                    helper.Guid,
                    false,
                    [],
                    new RollInfo(damageForm.DieType, rolls, 0),
                    false,
                    out _);
            }
        }
    }

    #endregion
}
