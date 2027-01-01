using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Validators;
using static ActionDefinitions;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Builders.Features.AutoPreparedSpellsGroupBuilder;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionAttributeModifiers;

namespace SolastaUnfinishedBusiness.Feats;

// 2024 variants of feats that existed with their 2014 text, plus the feats added from the later 2024 books
internal static partial class Feats2024Extra
{
    private static void BuildVariants(List<FeatDefinition> feats)
    {
        BuildAthlete2024(feats);
        BuildCharger2024(feats);
        BuildDualWielder2024(feats);
        BuildHeavyArmorMaster2024(feats);
        BuildMediumArmorMaster2024(feats);
        BuildInspiringLeader2024(feats);
        BuildPoisoner2024(feats);
        BuildAlert2024(feats);
        BuildLucky2024(feats);
        BuildHealer2024(feats);
        BuildShadowTouched2024(feats);
        BuildGenieMagic(feats);
        BuildSpellfireSpark(feats);
        BuildSpellfireAdept(feats);
        BuildBoons(feats);
        PlaceInCategories();
    }

    // the new feats and groups sit in the same category groups as the feats they replace or resemble
    private static void PlaceInCategories()
    {
        var db = DatabaseRepository.GetDatabase<FeatDefinition>();

        void Place(string name, params string[] analogNames)
        {
            if (!db.TryGetElement(name, out var feat))
            {
                return;
            }

            foreach (var group in db.ToList())
            {
                if (group == feat ||
                    group.GetFirstSubFeatureOfType<IGroupedFeat>() is not { } grouped ||
                    !grouped.GetSubFeats(true).Any(x => analogNames.Contains(x.Name)))
                {
                    continue;
                }

                group.AddFeats(feat);
            }
        }

        GroupFeats.FeatGroupBodyResilience.AddFeats(db.GetElement("FeatGroupResilient"), db.GetElement("FeatDurable"));
        GroupFeats.FeatGroupMeleeCombat.AddFeats(db.GetElement("FeatGroupMartialWeaponTraining"));
        GroupFeats.FeatGroupAgilityCombat.AddFeats(db.GetElement("FeatGroupSpeedy"));
        GroupFeats.FeatGroupTwoWeaponCombat.AddFeats(db.GetElement("FeatGroupDualWielder2024"));

        Place("FeatGroupLightlyArmored", "FeatGroupMediumArmor");
        Place("FeatGroupHeavilyArmored", "FeatGroupMediumArmor");
        Place("FeatGroupAthlete2024", "FeatGroupAthlete");
        Place("FeatGroupCharger2024", "FeatCharger");
        Place("FeatGroupHeavyArmorMaster2024", "FeatHeavyArmorMaster");
        Place("FeatGroupMediumArmorMaster2024", "FeatMediumArmorMaster");
        Place("FeatGroupInspiringLeader2024", "FeatInspiringLeader");
        Place("FeatGroupPoisoner2024", "FeatPoisoner");
        Place("FeatGroupShadowTouched2024", "FeatGroupShadowTouched", "FeatShadowTouchedInt");
        Place("FeatGroupGenieMagic", "FeatGroupFeyTouched");
        Place("FeatGroupSpellfireAdept", "FeatGroupEvocationAdept");
    }

    private static FeatDefinition AddOrigin(List<FeatDefinition> feats, FeatDefinition feat)
    {
        feats.Add(feat);
        Feats2024Set.Add(feat);
        GroupFeats.FeatGroupOrigin.AddFeats(feat);
        ArcanaUnleashedFeats.OriginFeatChoices.Add(feat.Name);

        return feat;
    }

    #region Athlete, Charger, Dual Wielder

    private static void BuildAthlete2024(List<FeatDefinition> feats)
    {
        // same climbing speed as the existing Athlete feat, without its Athletics proficiency
        BuildAbilityGroup(
            feats,
            "Athlete2024",
            ["Str", "Dex"],
            _ => [GetDefinition<FeatureDefinitionMovementAffinity>("MovementAffinityAthlete")]);
    }

    private static void BuildCharger2024(List<FeatDefinition> feats)
    {
        const string NAME = "FeatCharger2024";

        var movementAffinity = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinity{NAME}ImprovedDash")
            .SetGuiPresentationNoContent(true)
            .SetBaseSpeedAdditiveModifier(2)
            .AddToDB();

        var conditionAfterDash = ConditionDefinitionBuilder
            .Create($"Condition{NAME}ImprovedDash")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(movementAffinity)
            .AddToDB();

        var featureImprovedDash = FeatureDefinitionBuilder
            .Create($"Feature{NAME}ImprovedDash")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ActionFinishedByMeSpeedy(conditionAfterDash))
            .AddToDB();

        // the Charge Attack part reuses the 2014 Charger feat: one use per turn for extra damage or a shove
        BuildAbilityGroup(
            feats,
            "Charger2024",
            ["Str", "Dex"],
            _ =>
            [
                featureImprovedDash,
                GetDefinition<FeatureDefinitionPower>("PowerFeatCharger"),
                GetDefinition<FeatureDefinitionPowerSharedPool>("PowerFeatChargerAddDamage"),
                GetDefinition<FeatureDefinitionPowerSharedPool>("PowerFeatChargerShove")
            ]);
    }

    private static void BuildDualWielder2024(List<FeatDefinition> feats)
    {
        var attackModifier = FeatureDefinitionAttackModifierBuilder
            .Create("AttackModifierFeatDualWielder2024")
            .SetGuiPresentation(Category.Feature)
            .SetDualWield()
            .AddToDB();

        BuildAbilityGroup(feats, "DualWielder2024", ["Str", "Dex"], _ => [attackModifier]);
    }

    #endregion

    #region Armor Masters

    private static void BuildHeavyArmorMaster2024(List<FeatDefinition> feats)
    {
        var reduceDamage = FeatureDefinitionReduceDamageBuilder
            .Create("ReduceDamageFeatHeavyArmorMaster2024")
            .SetGuiPresentation(Category.Feature)
            .SetAlwaysActiveReducedDamage(
                (_, defender) => defender.RulesetCharacter?.TryGetAttributeValue(
                    AttributeDefinitions.ProficiencyBonus) ?? 0,
                DamageTypeBludgeoning, DamageTypePiercing, DamageTypeSlashing)
            .AddCustomSubFeatures(ValidatorsCharacter.HasHeavyArmor)
            .AddToDB();

        BuildAbilityGroup(
            feats,
            "HeavyArmorMaster2024",
            ["Str", "Con"],
            _ => [reduceDamage],
            customize: (builder, _) =>
                builder.SetArmorProficiencyPrerequisite(EquipmentDefinitions.HeavyArmorCategory));
    }

    private static void BuildMediumArmorMaster2024(List<FeatDefinition> feats)
    {
        // the armor class and stealth rules come from the existing Medium Armor Master hook in ArmorFeats
        BuildAbilityGroup(
            feats,
            "MediumArmorMaster2024",
            ["Str", "Dex"],
            _ => [],
            customize: (builder, _) =>
                builder.SetArmorProficiencyPrerequisite(EquipmentDefinitions.MediumArmorCategory));
    }

    #endregion

    #region Inspiring Leader

    private static void BuildInspiringLeader2024(List<FeatDefinition> feats)
    {
        var powerOriginal = GetDefinition<FeatureDefinitionPower>("PowerFeatInspiringLeader");

        BuildAbilityGroup(
            feats,
            "InspiringLeader2024",
            ["Wis", "Cha"],
            x => [
                FeatureDefinitionPowerBuilder
                    .Create($"PowerFeatInspiringLeader2024{x.Suffix}")
                    .SetGuiPresentation("PowerFeatInspiringLeader2024", Category.Feature, powerOriginal)
                    .SetUsesFixed(ActivationTime.Minute10, RechargeRate.ShortRest)
                    .SetExplicitAbilityScore(x.Attribute)
                    .SetEffectDescription(powerOriginal.EffectDescription)
                    .AddToDB()
            ]);
    }

    #endregion

    #region Poisoner

    private static void BuildPoisoner2024(List<FeatDefinition> feats)
    {
        // same poison crafting, poisoner's kit proficiency and poison resistance bypass as the existing feat
        BuildAbilityGroup(
            feats,
            "Poisoner2024",
            ["Dex", "Int"],
            _ => [.. GetDefinition<FeatDefinition>("FeatPoisoner").Features]);
    }

    #endregion

    #region Alert

    private static void BuildAlert2024(List<FeatDefinition> feats)
    {
        const string NAME = "FeatAlert2024";

        var attributeModifier = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifier{NAME}Initiative")
            .SetGuiPresentation(Category.Feature)
            .SetModifier(
                FeatureDefinitionAttributeModifier.AttributeModifierOperation.AddProficiencyBonus,
                AttributeDefinitions.Initiative)
            .AddToDB();

        var featureSwap = FeatureDefinitionBuilder
            .Create($"Feature{NAME}InitiativeSwap")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureSwap.AddCustomSubFeatures(new InitiativeEndListenerAlert2024(featureSwap));

        AddOrigin(feats, FeatDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(attributeModifier, featureSwap)
            .AddToDB());
    }

    // the swap is offered once initiative is rolled and trades places with the ally acting earliest, as long as
    // that ally acts before you do
    private sealed class InitiativeEndListenerAlert2024(FeatureDefinition featureSwap) : IInitiativeEndListener
    {
        public IEnumerator OnInitiativeEnded(GameLocationCharacter locationCharacter)
        {
            var battle = Gui.Battle;
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            if (battle == null ||
                rulesetCharacter == null ||
                rulesetCharacter.IsIncapacitated ||
                GetBestAlly(battle, locationCharacter) == null)
            {
                yield break;
            }

            yield return locationCharacter.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                locationCharacter,
                "AlertSwap",
                "CustomReactionAlertSwapDescription".Localized(Category.Reaction),
                ReactionValidated);

            yield break;

            void ReactionValidated()
            {
                var currentBattle = Gui.Battle;
                var ally = currentBattle == null ? null : GetBestAlly(currentBattle, locationCharacter);

                if (ally == null)
                {
                    return;
                }

                var myInitiative = locationCharacter.LastInitiative;

                currentBattle.ContenderModified(
                    locationCharacter, GameLocationBattle.ContenderModificationMode.Remove, false, false);
                currentBattle.ContenderModified(
                    ally, GameLocationBattle.ContenderModificationMode.Remove, false, false);
                locationCharacter.LastInitiative = ally.LastInitiative;
                ally.LastInitiative = myInitiative;
                currentBattle.initiativeSortedContenders.Sort(currentBattle);
                currentBattle.ContenderModified(
                    locationCharacter, GameLocationBattle.ContenderModificationMode.Add, false, false);
                currentBattle.ContenderModified(
                    ally, GameLocationBattle.ContenderModificationMode.Add, false, false);

                rulesetCharacter.LogCharacterUsedFeature(
                    featureSwap,
                    "Feedback/&FeatAlert2024InitiativeSwap",
                    false,
                    (ConsoleStyleDuplet.ParameterType.Initiative, locationCharacter.LastInitiative.ToString()),
                    (ConsoleStyleDuplet.ParameterType.Initiative, ally.LastInitiative.ToString()));
            }
        }

        private static GameLocationCharacter GetBestAlly(GameLocationBattle battle, GameLocationCharacter me)
        {
            return battle
                .GetContenders(me, isOppositeSide: false)
                .Where(x =>
                    x.RulesetCharacter is { IsIncapacitated: false } &&
                    x.LastInitiative > me.LastInitiative)
                .OrderByDescending(x => x.LastInitiative)
                .FirstOrDefault();
        }
    }

    #endregion

    #region Lucky

    private static void BuildLucky2024(List<FeatDefinition> feats)
    {
        const string NAME = "FeatLucky2024";

        var power = FeatureDefinitionPowerBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentation(NAME, Category.Feat, hidden: true)
            .SetUsesProficiencyBonus(ActivationTime.NoCost)
            .SetShowCasting(false)
            .AddToDB();

        // same d20 handling as the existing feat: spend a Luck Point to reroll a failed d20 Test of yours
        // or a successful attack against you
        power.AddCustomSubFeatures(new OtherFeats.CustomBehaviorLucky(power));

        AddOrigin(feats, FeatDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(power)
            .AddToDB());
    }

    #endregion

    #region Healer

    private static void BuildHealer2024(List<FeatDefinition> feats)
    {
        const string NAME = "FeatHealer2024";

        var conditionBattleMedic = ConditionDefinitionBuilder
            .Create($"Condition{NAME}BattleMedic")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        // the healer's kit has 10 uses
        var powerBattleMedic = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}BattleMedic")
            .SetGuiPresentation(Category.Feature, PowerFunctionGoodberryHealingOther)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest, 1, 10)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionBattleMedic))
                    .SetParticleEffectParameters(MagicWeapon)
                    .Build())
            .AddToDB();

        powerBattleMedic.AddCustomSubFeatures(new PowerOrSpellFinishedByMeBattleMedic(powerBattleMedic));

        // reroll a 1 on any die rolled for healing, which also covers healing spells
        var dieRollModifier = FeatureDefinitionDieRollModifierBuilder
            .Create($"DieRollModifier{NAME}HealingRerolls")
            .SetGuiPresentation(Category.Feature)
            .SetModifiers(RollContext.HealValueRoll, 1, 0, 1, "Feedback/&FeatHealer2024Reroll")
            .AddToDB();

        AddOrigin(feats, FeatDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feat)
            .SetFeatures(powerBattleMedic, dieRollModifier)
            .AddToDB());
    }

    private sealed class PowerOrSpellFinishedByMeBattleMedic(FeatureDefinitionPower power) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (baseDefinition != power)
            {
                yield break;
            }

            var healer = action.ActingCharacter;
            var rulesetHealer = healer.RulesetCharacter;
            var proficiencyBonus = rulesetHealer.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus);

            foreach (var target in action.ActionParams.TargetCharacters)
            {
                var rulesetTarget = target.RulesetCharacter;

                if (rulesetTarget is not { IsDeadOrDyingOrUnconscious: false } ||
                    rulesetTarget.MissingHitPoints == 0)
                {
                    continue;
                }

                // the target expends one of its Hit Point Dice, which the healer rolls
                var dieType = DieType.D6;

                if (rulesetTarget.GetOriginalHero() is { } heroTarget)
                {
                    if (heroTarget.RemainingHitDiceCount() == 0)
                    {
                        continue;
                    }

                    dieType = ArcanaUnleashedFeats.ExpendHitDie(heroTarget);
                }

                var roll = ((RulesetActor)rulesetHealer).RollDie(
                    dieType, RollContext.HealValueRoll, false, AdvantageType.None, out _, out _);

                EffectHelpers.StartVisualEffect(healer, target, CureWounds, EffectHelpers.EffectType.Effect);
                rulesetTarget.ReceiveHealing(roll + proficiencyBonus, true, rulesetHealer.Guid);
            }
        }
    }

    #endregion

    #region Shadow-Touched

    private static void BuildShadowTouched2024(List<FeatDefinition> feats)
    {
        const string NAME = "FeatShadowTouched2024";
        const string TAG = "ShadowTouched";

        // a single 1st level slot recharged on a long rest to cast the chosen spell once without a spell slot
        var castingSlots = Enumerable.Range(1, 20)
            .Select(level => new FeatureDefinitionCastSpell.SlotsByLevelDuplet { Slots = [1], Level = level })
            .ToList();

        BuildAbilityGroup(
            feats,
            "ShadowTouched2024",
            ["Int", "Wis", "Cha"],
            x =>
            {
                var castSpell = FeatureDefinitionCastSpellBuilder
                    .Create($"CastSpell{NAME}{x.Suffix}")
                    .SetGuiPresentation($"CastSpell{NAME}", Category.Feature)
                    .SetFocusType(EquipmentDefinitions.FocusType.None)
                    .SetSpellCastingOrigin(FeatureDefinitionCastSpell.CastingOrigin.Race)
                    .SetSpellCastingAbility(x.Attribute)
                    .SetSpellKnowledge(SpellKnowledge.Selection)
                    .SetSpellReadyness(SpellReadyness.AllKnown)
                    .SetSlotsRecharge(RechargeRate.LongRest)
                    .SetSlotsPerLevel(castingSlots)
                    .SetKnownCantrips(0, 1, FeatureDefinitionCastSpellBuilder.CasterProgression.Flat)
                    .SetKnownSpells(1, FeatureDefinitionCastSpellBuilder.CasterProgression.Flat)
                    .SetReplacedSpells(1, 0)
                    .SetUniqueLevelSlots(false)
                    .SetSpellList(SpellListDefinitions.SpellListAllSpells)
                    .AddRestrictedSchools(SchoolOfMagicDefinitions.SchoolIllusion,
                        SchoolOfMagicDefinitions.SchoolNecromancy)
                    .AddCustomSubFeatures(new FeatHelpers.SpellTag(TAG))
                    .AddToDB();

                var pointPool = FeatureDefinitionPointPoolBuilder
                    .Create($"PointPool{NAME}{x.Suffix}")
                    .SetGuiPresentationNoContent(true)
                    .SetSpellOrCantripPool(HeroDefinitions.PointsPoolType.Spell, 1, null, TAG, 1, 1)
                    .AddToDB();

                // invisibility is cast once per long rest without a spell slot from the feat repertoire
                var invocation = CustomInvocationDefinitionBuilder
                    .Create($"CustomInvocation{TAG}{Invisibility.Name}{x.Attribute}")
                    .SetGuiPresentation(Invisibility.GuiPresentation)
                    .AddCustomSubFeatures(ValidateRepertoireForAutoprepared.HasSpellCastingFeature(castSpell.Name))
                    .SetPoolType(InvocationPoolTypeCustom.Pools.PlaneMagic)
                    .SetGrantedSpell(Invisibility, longRestRecharge: true)
                    .AddToDB();

                var grantInvocations = FeatureDefinitionGrantInvocationsBuilder
                    .Create($"GrantInvocations{TAG}{x.Attribute}")
                    .SetGuiPresentationNoContent(true)
                    .SetInvocations(invocation)
                    .AddToDB();

                // invisibility and the chosen spell are also prepared on class repertoires
                var autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
                    .Create($"AutoPreparedSpells{NAME}{x.Suffix}")
                    .SetGuiPresentationNoContent(true)
                    .AddCustomSubFeatures(
                        ValidateRepertoireForAutoprepared.AnyClassOrSubclass,
                        AutoPreparedSpellsUpToMaxSpellSlotLevel.Marker,
                        new AutoPreparedSpellsFromFeatRepertoire(castSpell))
                    .SetPreparedSpellGroups(BuildSpellGroup(0, Invisibility))
                    .SetSpellcastingClass(null)
                    .SetAutoTag(TAG)
                    .AddToDB();

                return [castSpell, pointPool, grantInvocations, autoPreparedSpells];
            });
    }

    #endregion

    #region Genie Magic

    private static void BuildGenieMagic(List<FeatDefinition> feats)
    {
        const string NAME = "FeatGenieMagic";
        const string TAG = "GenieMagic";

        // one slot recharged on a long rest: level 1 until character level 11, level 2 until 17, then level 3
        var castingSlots = Enumerable.Range(1, 20)
            .Select(level => new FeatureDefinitionCastSpell.SlotsByLevelDuplet
            {
                Slots = level >= 17 ? [0, 0, 1] : level >= 11 ? [0, 1] : [1], Level = level
            })
            .ToList();

        BuildAbilityGroup(
            feats,
            "GenieMagic",
            ["Int", "Wis", "Cha"],
            x =>
            {
                var castSpell = FeatureDefinitionCastSpellBuilder
                    .Create($"CastSpell{NAME}{x.Suffix}")
                    .SetGuiPresentation($"CastSpell{NAME}", Category.Feature)
                    .SetFocusType(EquipmentDefinitions.FocusType.None)
                    .SetSpellCastingOrigin(FeatureDefinitionCastSpell.CastingOrigin.Race)
                    .SetSpellCastingAbility(x.Attribute)
                    .SetSpellKnowledge(SpellKnowledge.Selection)
                    .SetSpellReadyness(SpellReadyness.AllKnown)
                    .SetSlotsRecharge(RechargeRate.LongRest)
                    .SetSlotsPerLevel(castingSlots)
                    .SetKnownCantrips(0, 1, FeatureDefinitionCastSpellBuilder.CasterProgression.Flat)
                    .SetKnownSpells(1, FeatureDefinitionCastSpellBuilder.CasterProgression.Flat)
                    .SetReplacedSpells(1, 0)
                    .SetUniqueLevelSlots(false)
                    .SetSpellList(SpellListDefinitions.SpellListSorcerer)
                    .AddCustomSubFeatures(new FeatHelpers.SpellTag(TAG))
                    .AddToDB();

                // no spell list override so the level up screen keeps the Sorcerer spell list restriction
                var pointPool = FeatureDefinitionPointPoolBuilder
                    .Create($"PointPool{NAME}{x.Suffix}")
                    .SetGuiPresentationNoContent(true)
                    .SetSpellOrCantripPool(HeroDefinitions.PointsPoolType.Spell, 1, null, TAG, 1, 1)
                    .AddToDB();

                return [castSpell, pointPool];
            });
    }

    #endregion

    #region Spellfire Spark and Spellfire Adept

    private static void BuildSpellfireSpark(List<FeatDefinition> feats)
    {
        const string NAME = "FeatSpellfireSpark";
        const string FAMILY = "SpellfireSpark";

        var spellList = SpellListDefinitionBuilder
            .Create($"SpellList{NAME}")
            .SetGuiPresentationNoContent(true)
            .ClearSpells()
            .SetSpellsAtLevel(0, SacredFlame)
            .FinalizeSpells()
            .AddToDB();

        var conditionMagicAbsorption = ConditionDefinitionBuilder
            .Create($"Condition{NAME}MagicAbsorption")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        // once per turn, damage from a spell or magical effect is reduced by 1d4 unless incapacitated
        var reduceDamage = FeatureDefinitionReduceDamageBuilder
            .Create($"ReduceDamage{NAME}MagicAbsorption")
            .SetGuiPresentation(Category.Feature)
            .SetAlwaysActiveReducedDamage((attacker, defender) =>
            {
                var rulesetDefender = defender.RulesetCharacter;

                if (rulesetDefender is not { IsDeadOrDyingOrUnconscious: false, IsIncapacitated: false } ||
                    FeatureDefinitionReduceDamage.CurrentEffect is not (RulesetEffectSpell or RulesetEffectPower) ||
                    rulesetDefender.HasConditionOfType(conditionMagicAbsorption.Name))
                {
                    return 0;
                }

                rulesetDefender.InflictCondition(
                    conditionMagicAbsorption.Name,
                    DurationType.Round,
                    1,
                    TurnOccurenceType.StartOfTurn,
                    AttributeDefinitions.TagEffect,
                    rulesetDefender.guid,
                    rulesetDefender.CurrentFaction.Name,
                    1,
                    conditionMagicAbsorption.Name,
                    0,
                    0,
                    0);

                return defender.RulesetActor.RollDie(
                    DieType.D4, RollContext.None, false, AdvantageType.None, out _, out _);
            })
            .AddToDB();

        var groupFeats = new List<FeatDefinition>();

        foreach (var (suffix, attribute, _) in Abilities.Where(x => x.Suffix is "Int" or "Wis" or "Cha"))
        {
            var castSpell = FeatureDefinitionCastSpellBuilder
                .Create(FeatureDefinitionCastSpells.CastSpellGnomeShadow, $"CastSpell{NAME}{suffix}")
                .SetGuiPresentation($"CastSpell{NAME}", Category.Feature)
                .SetSpellCastingOrigin(FeatureDefinitionCastSpell.CastingOrigin.Race)
                .SetSpellCastingAbility(attribute)
                .SetSpellKnowledge(SpellKnowledge.FixedList)
                .SetKnownCantrips(1, 1, FeatureDefinitionCastSpellBuilder.CasterProgression.Flat)
                .AddCustomSubFeatures(new FeatHelpers.SpellTag(FAMILY))
                .SetSpellList(spellList)
                .AddToDB();

            var powerSacredFlame = FeatureDefinitionPowerBuilder
                .Create($"Power{NAME}SacredFlame{suffix}")
                .SetGuiPresentation($"Power{NAME}SacredFlame", Category.Feature, SacredFlame)
                .SetUsesProficiencyBonus(ActivationTime.BonusAction)
                .SetExplicitAbilityScore(attribute)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create(SacredFlame)
                        .SetSavingThrowData(
                            true,
                            AttributeDefinitions.Dexterity,
                            true,
                            EffectDifficultyClassComputation.AbilityScoreAndProficiency,
                            attribute)
                        .Build())
                .AddToDB();

            groupFeats.Add(FeatDefinitionBuilder
                .Create($"{NAME}{suffix}")
                .SetGuiPresentation(Category.Feat)
                .SetFeatures(reduceDamage, castSpell, powerSacredFlame)
                .SetFeatFamily(FAMILY)
                .AddToDB());
        }

        feats.AddRange(groupFeats);

        var group = Feats2024Set.Add(GroupFeats.MakeGroup($"FeatGroup{FAMILY}", FAMILY, groupFeats));

        GroupFeats.FeatGroupOrigin.AddFeats(group);
        ArcanaUnleashedFeats.OriginFeatChoices.Add(group.Name);
        ArcanaUnleashedFeats.OriginFeatChoices.AddRange(groupFeats.Select(x => x.Name));
    }

    private static void BuildSpellfireAdept(List<FeatDefinition> feats)
    {
        const string NAME = "FeatSpellfireAdept";

        var featureFueledSpellfire = FeatureDefinitionBuilder
            .Create($"Feature{NAME}FueledSpellfire")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureFueledSpellfire.AddCustomSubFeatures(
            new ArcanaUnleashedFeats.MagicEffectBeforeHitConfirmedOnEnemyFueledEvocation(
                featureFueledSpellfire,
                "FueledSpellfire",
                effect => effect.EffectDescription.EffectForms.Any(x =>
                    x.FormType == EffectForm.EffectFormType.Damage &&
                    x.DamageForm.DamageType == DamageTypeRadiant)));

        var featureSearingSpellfire = FeatureDefinitionBuilder
            .Create($"Feature{NAME}SearingSpellfire")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ModifyDamageAffinitySearingSpellfire())
            .AddToDB();

        BuildAbilityGroup(
            feats,
            "SpellfireAdept",
            ["Int", "Wis", "Cha"],
            _ => [featureFueledSpellfire, featureSearingSpellfire],
            customize: (builder, _) => builder.SetValidators((_, hero) =>
            {
                var guiFormat = Gui.Localize("Tooltip/&PreReqSpellfireSparkOrSpellcasting");
                var valid = hero.TrainedFeats.Any(x => x.FamilyTag == "SpellfireSpark") ||
                            hero.SpellRepertoires.Count > 0;

                return valid ? (true, guiFormat) : (false, Gui.Colorize(guiFormat, Gui.ColorFailure));
            }));
    }

    private sealed class ModifyDamageAffinitySearingSpellfire : IModifyDamageAffinity
    {
        public void ModifyDamageAffinity(RulesetActor attacker, RulesetActor defender, List<FeatureDefinition> features)
        {
            features.RemoveAll(x =>
                x is IDamageAffinityProvider
                {
                    DamageAffinityType: DamageAffinityType.Resistance,
                    DamageType: DamageTypeRadiant
                });
        }
    }

    #endregion
}
