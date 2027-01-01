using System.Collections;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static ActionDefinitions;
using static FeatureDefinitionAttributeModifier;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterRaceDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionMoveModes;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionSenses;

namespace SolastaUnfinishedBusiness.Races;

// Eberron: Forge of the Artificer (Khoravar, Kalashtar, Changeling, Shifter) and Ravenloft: The Horrors Within
// (Hexblood, Lupin). Dhampir and Reborn are in Races2024.cs.
internal static partial class Races2024Builder
{
    private static void LoadMoreSpecies()
    {
        LoadKhoravar();
        LoadKalashtar();
        LoadChangeling();
        LoadHexblood();
        LoadShifter();
        LoadLupin();
    }

    private static FeatureDefinitionPointPool SkillChoice(string name, int amount, params string[] skills)
    {
        return FeatureDefinitionPointPoolBuilder
            .Create($"PointPool{name}{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetPool(HeroDefinitions.PointsPoolType.Skill, amount)
            .RestrictChoices(skills)
            .AddToDB();
    }

    private static FeatureDefinition FeyAncestry(string name)
    {
        return Group($"{name}FeyAncestry", FeatureDefinitionConditionAffinitys.ConditionAffinityElfFeyAncestryCharm);
    }

    //
    // Khoravar
    //

    private static void LoadKhoravar()
    {
        var lethargy = FeatureDefinitionConditionAffinityBuilder
            .Create($"ConditionAffinityKhoravarLethargyResilience{Suffix}")
            .SetGuiPresentationNoContent(true)
            .SetConditionType(ConditionDefinitions.ConditionAsleep)
            .SetSavingThrowAdvantageType(AdvantageType.Advantage)
            .AddToDB();

        var raceKhoravar = NewRace(Human, "Khoravar", true,
            MoveModeMove6,
            SenseNormalVision,
            SenseDarkvision,
            Languages,
            FeyAncestry("Khoravar"),
            CantripCast("Khoravar", AttributeDefinitions.Charisma, SpellDefinitions.ViciousMockery),
            Group("KhoravarLethargyResilience", lethargy),
            Group("KhoravarSkillVersatility", FlexibleBackgroundsContext.SkillOne));

        raceKhoravar.GuiPresentation.spriteReference = Sprites.GetSprite("Khoravar2024", Resources.Khoravar, 1024, 512);
    }

    //
    // Kalashtar
    //

    private static void LoadKalashtar()
    {
        var dualMind = FeatureDefinitionSavingThrowAffinityBuilder
            .Create($"SavingThrowAffinityKalashtarDualMind{Suffix}")
            .SetGuiPresentationNoContent(true)
            .SetAffinities(CharacterSavingThrowAffinity.Advantage, false,
                AttributeDefinitions.Wisdom, AttributeDefinitions.Charisma)
            .AddToDB();

        var raceKalashtar = NewRace(Human, "Kalashtar", true,
            MoveModeMove6,
            SenseNormalVision,
            Languages,
            Group("KalashtarDualMind", dualMind),
            Group("KalashtarMentalDiscipline", Resist(DamageTypePsychic)),
            Group("KalashtarSeveredFromDreams", FlexibleBackgroundsContext.SkillOne));

        raceKalashtar.GuiPresentation.spriteReference = Sprites.GetSprite("Kalashtar2024", Resources.Kalashtar, 1024, 512);
    }

    //
    // Changeling
    //

    private static void LoadChangeling()
    {
        var abilityCheck = FeatureDefinitionAbilityCheckAffinityBuilder
            .Create($"AbilityCheckAffinityChangelingShapeShifter{Suffix}")
            .SetGuiPresentationNoContent(true)
            .BuildAndSetAffinityGroups(CharacterAbilityCheckAffinity.Advantage,
                abilityProficiencyPairs: (AttributeDefinitions.Charisma, string.Empty))
            .AddToDB();

        var condition = ConditionDefinitionBuilder
            .Create($"ConditionChangelingShapeShifter{Suffix}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionGuided)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(abilityCheck)
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create($"PowerChangelingShapeShifter{Suffix}")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerTraditionOpenHandWholenessOfBody)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .Build())
            .AddToDB();

        var raceChangeling = NewRace(Human, "Changeling", true,
            MoveModeMove6,
            SenseNormalVision,
            Languages,
            SkillChoice("ChangelingInstincts", 2,
                SkillDefinitions.Deception, SkillDefinitions.Insight, SkillDefinitions.Intimidation,
                SkillDefinitions.Persuasion),
            power);

        raceChangeling.GuiPresentation.spriteReference = Sprites.GetSprite("Changeling2024", Resources.Changeling, 1024, 512);
    }

    //
    // Hexblood
    //

    private static void LoadHexblood()
    {
        // Hex and Disguise Self are not in the base game: the closest spells stand in unless the mod adds them
        var hex = TryGetDefinition<SpellDefinition>("Hex", out var hexSpell) ? hexSpell : SpellDefinitions.Bane;
        var disguise = TryGetDefinition<SpellDefinition>("DisguiseSelf", out var disguiseSpell)
            ? disguiseSpell
            : SpellDefinitions.CharmPerson;

        var castHex = FeatureDefinitionCastSpellBuilder
            .Create($"CastSpellHexbloodHexMagic{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetSpellCastingOrigin(FeatureDefinitionCastSpell.CastingOrigin.Race)
            .SetSpellCastingAbility(AttributeDefinitions.Charisma)
            .SetSpellKnowledge(SpellKnowledge.FixedList)
            .SetSpellReadyness(SpellReadyness.AllKnown)
            .SetSlotsRecharge(RechargeRate.LongRest)
            .SetSlotsPerLevel(
                Enumerable.Range(1, 20)
                    .Select(level => new FeatureDefinitionCastSpell.SlotsByLevelDuplet { Slots = [2], Level = level })
                    .ToList())
            .SetReplacedSpells(1, 0)
            .SetKnownCantrips(0, 1, FeatureDefinitionCastSpellBuilder.CasterProgression.Flat)
            .SetSpellList(
                SpellListDefinitionBuilder
                    .Create($"SpellListHexbloodHexMagic{Suffix}")
                    .SetGuiPresentationNoContent(true)
                    .ClearSpells()
                    .SetSpellsAtLevel(1, hex, disguise)
                    .FinalizeSpells(true, 1)
                    .AddToDB())
            .AddToDB();

        var raceHexblood = NewRace(Human, "Hexblood", true,
            MoveModeMove6,
            SenseNormalVision,
            SenseDarkvision,
            Languages,
            FeyAncestry("Hexblood"),
            castHex);

        raceHexblood.GuiPresentation.spriteReference = Sprites.GetSprite("Hexblood2024", Resources.Hexblood, 1024, 512);
    }

    //
    // Shifter
    //

    private static void LoadShifter()
    {
        var parent = NewParent(Human, "Shifter",
            MoveModeMove6,
            SenseNormalVision,
            SenseDarkvision,
            Languages,
            SkillChoice("ShifterBestialInstincts", 1,
                SkillDefinitions.Acrobatics, SkillDefinitions.Athletics, SkillDefinitions.Intimidation,
                SkillDefinitions.Survival));

        var beasthide = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifierShifterBeasthide{Suffix}")
            .SetGuiPresentationNoContent(true)
            .SetModifier(AttributeModifierOperation.Additive, AttributeDefinitions.ArmorClass, 1)
            .AddToDB();

        var longtooth = FeatureDefinitionBuilder
            .Create($"FeatureShifterLongtooth{Suffix}")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new ModifyWeaponAttackModeBestial(DamageTypePiercing, DieType.D6))
            .AddToDB();

        var swiftstride = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinityShifterSwiftstride{Suffix}")
            .SetGuiPresentationNoContent(true)
            .SetBaseSpeedAdditiveModifier(2)
            .AddToDB();

        var wildhunt = FeatureDefinitionAbilityCheckAffinityBuilder
            .Create($"AbilityCheckAffinityShifterWildhunt{Suffix}")
            .SetGuiPresentationNoContent(true)
            .BuildAndSetAffinityGroups(CharacterAbilityCheckAffinity.Advantage,
                abilityProficiencyPairs: (AttributeDefinitions.Wisdom, string.Empty))
            .AddToDB();

        var spriteShifter = Sprites.GetSprite("Shifter2024", Resources.Shifter, 1024, 512);

        parent.GuiPresentation.spriteReference = spriteShifter;

        NewSubrace(parent, Human, "ShifterBeasthide", BuildShifting("Beasthide", beasthide, true))
            .GuiPresentation.spriteReference = spriteShifter;
        NewSubrace(parent, Human, "ShifterLongtooth", BuildShifting("Longtooth", longtooth, false))
            .GuiPresentation.spriteReference = spriteShifter;
        NewSubrace(parent, Human, "ShifterSwiftstride", BuildShifting("Swiftstride", swiftstride, false))
            .GuiPresentation.spriteReference = spriteShifter;
        NewSubrace(parent, Human, "ShifterWildhunt", BuildShifting("Wildhunt", wildhunt, false))
            .GuiPresentation.spriteReference = spriteShifter;
    }

    private static FeatureDefinitionPower BuildShifting(string option, FeatureDefinition feature, bool extraDie)
    {
        var powerName = $"PowerShifter{option}Shifting{Suffix}";

        var condition = ConditionDefinitionBuilder
            .Create($"ConditionShifter{option}{Suffix}")
            .SetGuiPresentation(powerName, Category.Feature, ConditionDefinitions.ConditionBullsStrength)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(feature)
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create(powerName)
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerTraditionOpenHandWholenessOfBody)
            .SetUsesProficiencyBonus(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(new PowerOrSpellFinishedByMeShifting(extraDie));

        return power;
    }

    // Temporary Hit Points equal to 2 x Proficiency Bonus, plus 1d6 for Beasthide
    private sealed class PowerOrSpellFinishedByMeShifting(bool extraDie) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var character = action.ActingCharacter.RulesetCharacter;
            var amount = 2 * character.TryGetAttributeValue(AttributeDefinitions.ProficiencyBonus);

            if (extraDie)
            {
                amount += character.RollDie(DieType.D6, RollContext.None, false, AdvantageType.None, out _, out _);
            }

            character.ReceiveTemporaryHitPoints(
                amount, DurationType.Minute, 1, TurnOccurenceType.EndOfTurn, character.Guid);

            yield break;
        }
    }

    // Unarmed Strikes deal the given damage type (and at least the given die)
    private sealed class ModifyWeaponAttackModeBestial(string damageType, DieType dieType) : IModifyWeaponAttackMode
    {
        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem weapon,
            bool canAddAbilityDamageBonus)
        {
            if (attackMode == null || !ValidatorsWeapon.IsUnarmed(attackMode))
            {
                return;
            }

            var damage = attackMode.EffectDescription.FindFirstDamageForm();

            if (damage == null)
            {
                return;
            }

            damage.DamageType = damageType;

            if (damage.DieType < dieType)
            {
                damage.DieType = dieType;
                damage.DiceNumber = 1;
            }
        }
    }

    //
    // Lupin
    //

    private static void LoadLupin()
    {
        var featureSlashing = FeatureDefinitionBuilder
            .Create($"FeatureLupinFeralPounce{Suffix}")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new ModifyWeaponAttackModeBestial(DamageTypeSlashing, DieType.D1))
            .AddToDB();

        // Tier 2: the Shove is a bonus action instead of part of the Unarmed Strike hit
        var actionAffinityShove = FeatureDefinitionActionAffinityBuilder
            .Create($"ActionAffinityLupinFeralPounce{Suffix}")
            .SetGuiPresentationNoContent(true)
            .SetAuthorizedActions(Id.ShoveBonus)
            .AddToDB();

        var combatAffinityHowl = FeatureDefinitionCombatAffinityBuilder
            .Create($"CombatAffinityLupinHowl{Suffix}")
            .SetGuiPresentationNoContent(true)
            .SetMyAttackAdvantage(AdvantageType.Disadvantage)
            .AddToDB();

        var savingThrowAffinityHowl = FeatureDefinitionSavingThrowAffinityBuilder
            .Create($"SavingThrowAffinityLupinHowl{Suffix}")
            .SetGuiPresentationNoContent(true)
            .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false, AttributeDefinitions.AbilityScoreNames)
            .AddToDB();

        var powerName = $"PowerLupinHowl{Suffix}";

        var conditionHowl = ConditionDefinitionBuilder
            .Create($"ConditionLupinHowl{Suffix}")
            .SetGuiPresentation(powerName, Category.Feature, ConditionDefinitions.ConditionFrightened)
            .SetPossessive()
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(combatAffinityHowl, savingThrowAffinityHowl)
            .AddToDB();

        var powerHowl = FeatureDefinitionPowerBuilder
            .Create(powerName)
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerDomainLawHolyRetribution)
            .SetUsesProficiencyBonus(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Sphere, 3)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Wisdom,
                        true,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency,
                        AttributeDefinitions.Constitution)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionHowl, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddToDB();

        var raceLupin = NewRace(Human, "Lupin", true,
            MoveModeMove6,
            SenseNormalVision,
            SenseDarkvision,
            Languages,
            Group("LupinFeralPounce", featureSlashing, actionAffinityShove),
            powerHowl,
            SkillChoice("LupinWerewolfInstincts", 1,
                SkillDefinitions.Perception, SkillDefinitions.Stealth, SkillDefinitions.Survival));

        raceLupin.GuiPresentation.spriteReference = Sprites.GetSprite("Lupin2024", Resources.Lupin, 1024, 512);
    }
}
