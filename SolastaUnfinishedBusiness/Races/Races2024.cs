using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Feats;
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

// the 2024 Player's Handbook species (plus Warforged), built from the existing game and mod assets.
// every race and subrace here is tagged 2024 through Races2024, which drives the two hide settings.
internal static class Races2024Builder
{
    private const string Suffix = "2024";

    // everything below (parents, races and subraces) is a 2024 race
    internal static HashSet<CharacterRaceDefinition> AllRaces { get; } = [];

    // races that show in the mod manager list
    internal static List<CharacterRaceDefinition> Races { get; } = [];

    // subraces that show in the mod manager list
    internal static List<CharacterRaceDefinition> Subraces { get; } = [];

    // parents that only exist to hold subraces, they follow the visibility of their subraces
    internal static List<CharacterRaceDefinition> Parents { get; } = [];

    internal static void Load()
    {
        LoadHalfling();
        LoadHuman();
        LoadOrc();
        LoadDwarf();
        LoadWarforged();
        LoadDhampir();
        LoadReborn();
        LoadAasimar();
        LoadGnome();
        LoadGoliath();
        LoadDragonborn();
        LoadElf();
        LoadTiefling();
    }

    //
    // helpers
    //

    private static T Get<T>(string name) where T : BaseDefinition
    {
        if (TryGetDefinition<T>(name, out var definition))
        {
            return definition;
        }

        throw new System.Exception($"Races2024: {typeof(T).Name} '{name}' was not found");
    }

    private static CharacterRaceDefinition NewRace(
        CharacterRaceDefinition template, string name, bool visibleInManager, params FeatureDefinition[] level1)
    {
        // the game loads the origin portraits by race name (Gui/Bitmaps/MorphotypePortraits/<RaceName>_<Gender>_Origin_*)
        // and throws an InvalidKeyException on the identity stage for any race it doesn't ship, same as Malakh
        var racePresentation = template.RacePresentation.DeepCopy();

        if (racePresentation.originOptions.Count > 1)
        {
            racePresentation.originOptions.RemoveRange(1, racePresentation.originOptions.Count - 1);
        }

        var race = CharacterRaceDefinitionBuilder
            .Create(template, $"Race{name}{Suffix}")
            .SetGuiPresentation(Category.Race, template.GuiPresentation.SpriteReference)
            .SetRacePresentation(racePresentation)
            .SetFeaturesAtLevel(1, level1)
            .AddToDB();

        race.subRaces.Clear();
        AllRaces.Add(race);

        if (visibleInManager)
        {
            Races.Add(race);
        }

        return race;
    }

    private static CharacterRaceDefinition NewParent(
        CharacterRaceDefinition template, string name, params FeatureDefinition[] level1)
    {
        var parent = NewRace(template, name, false, level1);

        Parents.Add(parent);

        return parent;
    }

    private static CharacterRaceDefinition NewSubrace(
        CharacterRaceDefinition parent,
        CharacterRaceDefinition template,
        string name,
        params FeatureDefinition[] level1)
    {
        var race = NewRace(template, name, false, level1);

        Races.Remove(race);
        Subraces.Add(race);
        parent.SubRaces.Add(race);

        return race;
    }

    private static readonly Dictionary<string, FeatureDefinition> Resistances = [];

    // own resistance features so they have a proper title and description in the race screen
    private static FeatureDefinition Resist(string damageType)
    {
        if (Resistances.TryGetValue(damageType, out var feature))
        {
            return feature;
        }

        feature = FeatureDefinitionDamageAffinityBuilder
            .Create($"DamageAffinity{damageType.Replace("Damage", string.Empty)}Resistance{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetDamageAffinityType(DamageAffinityType.Resistance)
            .SetDamageType(damageType)
            .AddToDB();

        Resistances.Add(damageType, feature);

        return feature;
    }

    // reuse the picture of an existing race
    private static CharacterRaceDefinition WithSprite(CharacterRaceDefinition race, CharacterRaceDefinition source)
    {
        race.GuiPresentation.spriteReference = source.GuiPresentation.SpriteReference;

        return race;
    }

    // Common plus the race's own language
    private static FeatureDefinition Lang(string race, string title, string language)
    {
        return FeatureDefinitionProficiencyBuilder
            .Create($"Proficiency{race}Languages{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetProficiencies(ProficiencyType.Language, "Language_Common", language)
            .AddToDB();
    }

    // races without an own language get Common plus one language of choice
    private static readonly FeatureDefinition Languages = FlexibleRacesContext.FeatureSetLanguageCommonPlusOne;

    // one slot of the given level, available from level 1
    private static List<FeatureDefinitionCastSpell.SlotsByLevelDuplet> FirstLevelSlot()
    {
        return Enumerable.Range(1, 20)
            .Select(level => new FeatureDefinitionCastSpell.SlotsByLevelDuplet { Slots = [1], Level = level })
            .ToList();
    }

    // cantrips are always known, the level 1 and 2 spells arrive at character level 3 and 5 as in the 2024 tables
    private static FeatureDefinitionCastSpell FixedCast(
        string name, string ability, SpellDefinition[] cantrips, SpellDefinition level3 = null,
        SpellDefinition level5 = null)
    {
        var spellList = SpellListDefinitionBuilder
            .Create($"SpellList{name}{Suffix}")
            .SetGuiPresentationNoContent(true)
            .ClearSpells()
            .SetSpellsAtLevel(0, cantrips);

        if (level3 != null)
        {
            spellList.SetSpellsAtLevel(1, level3);
        }

        if (level5 != null)
        {
            spellList.SetSpellsAtLevel(2, level5);
        }

        var hasLeveled = level3 != null;

        return FeatureDefinitionCastSpellBuilder
            .Create($"CastSpell{name}{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetSpellCastingOrigin(FeatureDefinitionCastSpell.CastingOrigin.Race)
            .SetSpellCastingAbility(ability)
            .SetSpellKnowledge(SpellKnowledge.FixedList)
            .SetSpellReadyness(SpellReadyness.AllKnown)
            .SetSlotsRecharge(RechargeRate.LongRest)
            .SetSlotsPerLevel(hasLeveled
                ? SharedSpellsContext.RaceCastingSlots
                : SharedSpellsContext.RaceEmptyCastingSlots)
            .SetReplacedSpells(1, 0)
            .SetKnownCantrips(cantrips.Length, 1, FeatureDefinitionCastSpellBuilder.CasterProgression.Flat)
            .SetSpellList(spellList.FinalizeSpells(true, level5 != null ? 2 : level3 != null ? 1 : 0).AddToDB())
            .AddToDB();
    }

    // a cantrip picked from a class spell list, plus the level 3 and 5 lineage spells, same pattern as the Wood Elf Magic feat
    private static FeatureDefinition[] ChoiceCast(
        string name, string ability, SpellListDefinition source, SpellDefinition level3, SpellDefinition level5)
    {
        var tag = $"{name}{Suffix}Magic";

        var spellList = SpellListDefinitionBuilder
            .Create($"SpellList{name}{Suffix}Choice")
            .SetGuiPresentationNoContent(true)
            .ClearSpells()
            .FinalizeSpells(true, 0)
            .AddToDB();

        // explicitly re-use the class cantrip list so custom cantrips added to it show here
        spellList.SpellsByLevel[0].Spells = source.SpellsByLevel[0].Spells;

        var castSpell = FeatureDefinitionCastSpellBuilder
            .Create($"CastSpell{name}{Suffix}Choice")
            .SetGuiPresentation(Category.Feature)
            .SetSpellCastingOrigin(FeatureDefinitionCastSpell.CastingOrigin.Race)
            .SetSpellCastingAbility(ability)
            .SetSpellKnowledge(SpellKnowledge.Selection)
            .SetSpellReadyness(SpellReadyness.AllKnown)
            .SetSlotsRecharge(RechargeRate.LongRest)
            .SetSlotsPerLevel(SharedSpellsContext.RaceCastingSlots)
            .SetReplacedSpells(1, 0)
            .SetKnownCantrips(1, 1, FeatureDefinitionCastSpellBuilder.CasterProgression.Flat)
            .AddCustomSubFeatures(new FeatHelpers.SpellTag(tag, true))
            .SetSpellList(spellList)
            .AddToDB();

        var pointPool = FeatureDefinitionPointPoolBuilder
            .Create($"PointPool{name}{Suffix}Cantrip")
            .SetGuiPresentationNoContent(true)
            .SetSpellOrCantripPool(HeroDefinitions.PointsPoolType.Cantrip, 1, spellList, tag)
            .AddToDB();

        return [castSpell, pointPool];
    }

    // cantrip only cast spell, gives the casting ability for a fixed cantrip
    private static FeatureDefinitionCastSpell CantripCast(string name, string ability, SpellDefinition cantrip)
    {
        return FixedCast(name, ability, [cantrip]);
    }

    private static FeatureDefinitionAttributeModifier HitPointPerLevel()
    {
        return FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifierDwarvenToughness{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetModifier(AttributeModifierOperation.Additive, AttributeDefinitions.HitPointBonusPerLevel, 1)
            .AddToDB();
    }

    private static FeatureDefinitionConditionAffinity PoisonAdvantage(string name)
    {
        return FeatureDefinitionConditionAffinityBuilder
            .Create($"ConditionAffinity{name}PoisonAdvantage{Suffix}")
            .SetGuiPresentationNoContent(true)
            .SetConditionType(ConditionDefinitions.ConditionPoisoned)
            .SetSavingThrowAdvantageType(AdvantageType.Advantage)
            .AddToDB();
    }

    private static FeatureDefinitionFeatureSet Group(string name, params FeatureDefinition[] features)
    {
        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{name}{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(features)
            .AddToDB();
    }

    //
    // Halfling
    //

    private static void LoadHalfling()
    {
        NewRace(Halfling, "Halfling", true,
            MoveModeMove6,
            SenseNormalVision,
            Lang("Halfling", "Halfling", "Language_Halfling"),
            Group("HalflingBrave", FeatureDefinitionConditionAffinitys.ConditionAffinityHalflingBrave),
            Group("HalflingNimbleness", FeatureDefinitionMoveThroughEnemyModifiers
                .MoveThroughEnemyModifierHalflingNimbleness),
            Group("HalflingLuck", FeatureDefinitionDieRollModifiers.DieRollModifierHalfingLucky));
    }

    //
    // Human
    //

    private static FeatureDefinitionPointPool _pointPoolHumanVersatile;

    private static void LoadHuman()
    {
        // restricted choices are filled by LateLoadHuman: the origin feats do not exist yet when races load
        _pointPoolHumanVersatile = FeatureDefinitionPointPoolBuilder
            .Create($"PointPoolHumanVersatile{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetPool(HeroDefinitions.PointsPoolType.Feat, 1)
            .AddToDB();

        var pointPoolFeat = _pointPoolHumanVersatile;

        NewRace(Human, "Human", true,
            MoveModeMove6,
            SenseNormalVision,
            Languages,
            Group("HumanSkillful", FlexibleBackgroundsContext.SkillOne),
            pointPoolFeat);
    }

    // feats are created late, so the Versatile pool can only list every Origin feat once they all exist
    internal static void LateLoadHuman()
    {
        if (_pointPoolHumanVersatile == null)
        {
            return;
        }

        _pointPoolHumanVersatile.RestrictedChoices.SetRange(
            ArcanaUnleashedFeats.OriginFeatChoices
                .Concat(Tabletop2024Context.GetOriginFeatNames())
                .Distinct()
                .OrderBy(x => x));
    }

    //
    // Orc
    //

    private static void LoadOrc()
    {
        var powerAdrenalineRush = Get<FeatureDefinitionPower>("PowerHalfOrcAdrenalineRush");

        NewRace(HalfOrc, "Orc", true,
            MoveModeMove6,
            SenseSuperiorDarkvision,
            Lang("Orc", "Orcish", "Language_Orc"),
            powerAdrenalineRush,
            FeatureDefinitionDamageAffinitys.DamageAffinityHalfOrcRelentlessEndurance);
    }

    //
    // Dwarf
    //

    private static void LoadDwarf()
    {
        var senseStonecunning = FeatureDefinitionSenseBuilder
            .Create($"SenseDwarfStonecunning{Suffix}")
            .SetGuiPresentationNoContent(true)
            .SetSense(SenseMode.Type.Tremorsense, 12)
            .AddToDB();

        var conditionStonecunning = ConditionDefinitionBuilder
            .Create($"ConditionDwarfStonecunning{Suffix}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDarkvision)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(senseStonecunning)
            .AddToDB();

        var powerStonecunning = FeatureDefinitionPowerBuilder
            .Create($"PowerDwarfStonecunning{Suffix}")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerTraditionOpenHandWholenessOfBody)
            .SetUsesProficiencyBonus(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionStonecunning))
                    .Build())
            .AddToDB();

        NewRace(Dwarf, "Dwarf", true,
            MoveModeMove6,
            SenseSuperiorDarkvision,
            Lang("Dwarf", "Dwarvish", "Language_Dwarvish"),
            Group("DwarvenResilience",
                FeatureDefinitionDamageAffinitys.DamageAffinityPoisonResistance,
                PoisonAdvantage("Dwarf")),
            HitPointPerLevel(),
            powerStonecunning);
    }

    //
    // Warforged
    //

    private static void LoadWarforged()
    {
        var attributeModifierAc = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifierWarforgedIntegratedProtection{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetModifier(AttributeModifierOperation.Additive, AttributeDefinitions.ArmorClass, 1)
            .AddToDB();

        WithSprite(NewRace(Human, "Warforged", true,
            MoveModeMove6,
            SenseNormalVision,
            Languages,
            Group("WarforgedConstructResilience",
                FeatureDefinitionDamageAffinitys.DamageAffinityPoisonResistance,
                PoisonAdvantage("Warforged")),
            attributeModifierAc,
            Group("WarforgedSentrysRest",
                FeatureDefinitionConditionAffinitys.ConditionAffinityElfFeyAncestrySleep),
            Group("WarforgedSpecializedDesign", FlexibleBackgroundsContext.SkillOne,
                FlexibleBackgroundsContext.ToolChoice)),
            Get<CharacterRaceDefinition>("RaceBattleborn"));
    }

    //
    // Dhampir (Ravenloft: The Horrors Within)
    //

    private const string TagVampiricBite = "VampiricBite";
    private const string ConditionVampiricBiteStrengthenedName = "ConditionDhampirVampiricBiteStrengthened2024";

    private static void LoadDhampir()
    {
        // the bite replaces the damage of your Unarmed Strike with 1d4 + Constitution modifier Piercing
        var featureBite = FeatureDefinitionBuilder
            .Create($"FeatureDhampirVampiricBite{Suffix}")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new ModifyWeaponAttackModeVampiricBite())
            .AddToDB();

        var featureStrengthened = FeatureDefinitionBuilder
            .Create($"FeatureDhampirVampiricBiteStrengthened{Suffix}")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new ModifyAttackActionModifierVampiricBite())
            .AddToDB();

        ConditionDefinitionBuilder
            .Create(ConditionVampiricBiteStrengthenedName)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBullsStrength)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(featureStrengthened)
            .SetSpecialInterruptions(ConditionInterruption.Attacks, ConditionInterruption.AbilityCheck)
            .AddToDB();

        var pool = FeatureDefinitionPowerBuilder
            .Create($"PowerDhampirVampiricBitePool{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetUsesProficiencyBonus(ActivationTime.NoCost)
            .AddToDB();

        pool.AddCustomSubFeatures(ModifyPowerVisibility.Hidden);

        var powerDrain = BuildVampiricBitePower("Drain", featureBite, pool);
        var powerStrengthen = BuildVampiricBitePower("Strengthen", featureBite, pool);

        pool.AddCustomSubFeatures(new PhysicalAttackFinishedByMeVampiricBite(pool));

        var spiderClimb = Group("DhampirSpiderClimb", Get<FeatureDefinitionMoveMode>("MoveModeClimb6"));

        var race = NewRace(Human, "Dhampir", true,
            MoveModeMove6,
            SenseNormalVision,
            SenseDarkvision,
            Languages,
            Group("DhampirTraceOfUndeath", Resist(DamageTypeNecrotic)),
            pool,
            powerDrain,
            powerStrengthen);

        race.FeatureUnlocks.Add(new FeatureUnlockByLevel(spiderClimb, 3));

        race.GuiPresentation.spriteReference = Sprites.GetSprite("Dhampir2024", Resources.Dhampir, 1024, 512);
    }

    private static FeatureDefinitionPower BuildVampiricBitePower(
        string mode, FeatureDefinition featureBite, FeatureDefinitionPower pool)
    {
        var condition = ConditionDefinitionBuilder
            .Create($"ConditionDhampirVampiricBite{mode}{Suffix}")
            .SetGuiPresentation($"PowerDhampirVampiricBite{mode}{Suffix}", Category.Feature,
                ConditionDefinitions.ConditionDivineFavor)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(featureBite)
            .AddToDB();

        return FeatureDefinitionPowerSharedPoolBuilder
            .Create($"PowerDhampirVampiricBite{mode}{Suffix}")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerDomainLawHolyRetribution)
            .SetUniqueInstance()
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .Build())
            .SetSharedPool(ActivationTime.NoCost, pool)
            .AddToDB();
    }

    private sealed class PhysicalAttackFinishedByMeVampiricBite(FeatureDefinitionPower pool)
        : IPhysicalAttackFinishedByMe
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
            var hasDrain = rulesetAttacker.TryGetConditionOfCategoryAndType(
                AttributeDefinitions.TagEffect, $"ConditionDhampirVampiricBiteDrain{Suffix}", out var drain);
            var hasStrengthen = rulesetAttacker.TryGetConditionOfCategoryAndType(
                AttributeDefinitions.TagEffect, $"ConditionDhampirVampiricBiteStrengthen{Suffix}", out var strengthen);

            if (!hasDrain && !hasStrengthen)
            {
                yield break;
            }

            if (hasDrain)
            {
                rulesetAttacker.RemoveCondition(drain);
            }

            if (hasStrengthen)
            {
                rulesetAttacker.RemoveCondition(strengthen);
            }

            // the use is regained if the bite did not land as an Unarmed Strike
            if (action.AttackRollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                damageAmount <= 0 ||
                !ValidatorsWeapon.IsUnarmed(attackMode))
            {
                rulesetAttacker.UpdateUsageForPower(pool, -1);

                yield break;
            }

            // no benefit against Constructs and Undead
            var family = defender.RulesetCharacter?.CharacterFamily;

            if (family == CharacterFamilyDefinitions.Construct.Name ||
                family == CharacterFamilyDefinitions.Undead.Name)
            {
                yield break;
            }

            if (hasDrain)
            {
                rulesetAttacker.ReceiveHealing(damageAmount, true, rulesetAttacker.Guid);
                EffectHelpers.StartVisualEffect(
                    attacker, attacker, SpellDefinitions.CureWounds, EffectHelpers.EffectType.Effect);

                yield break;
            }

            var bonus = RulesetCondition.CreateActiveCondition(
                rulesetAttacker.Guid,
                Get<ConditionDefinition>(ConditionVampiricBiteStrengthenedName),
                DurationType.Minute,
                1,
                TurnOccurenceType.EndOfTurn,
                rulesetAttacker.Guid,
                rulesetAttacker.CurrentFaction.Name);

            bonus.Amount = damageAmount;
            rulesetAttacker.AddConditionOfCategory(AttributeDefinitions.TagEffect, bonus);
        }
    }

    private sealed class ModifyWeaponAttackModeVampiricBite : IModifyWeaponAttackMode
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

            damage.DamageType = DamageTypePiercing;
            damage.DieType = DieType.D4;
            damage.DiceNumber = 1;

            if (!canAddAbilityDamageBonus)
            {
                return;
            }

            // Constitution modifier instead of the one the Unarmed Strike normally uses
            var oldValue = AttributeDefinitions.ComputeAbilityScoreModifier(
                character.TryGetAttributeValue(attackMode.AbilityScore));
            var newValue = AttributeDefinitions.ComputeAbilityScoreModifier(
                character.TryGetAttributeValue(AttributeDefinitions.Constitution));

            damage.BonusDamage += newValue - oldValue;
        }
    }

    // the Strengthen bonus is added to the next attack roll or ability check within 1 minute
    private sealed class ModifyAttackActionModifierVampiricBite : IModifyAttackActionModifier, IModifyAbilityCheck
    {
        public void MinRoll(
            RulesetCharacter character,
            int baseBonus,
            string abilityScoreName,
            string proficiencyName,
            List<TrendInfo> advantageTrends,
            List<TrendInfo> modifierTrends,
            ref int rollModifier,
            ref int minRoll)
        {
            var condition = Get<ConditionDefinition>(ConditionVampiricBiteStrengthenedName);

            if (!character.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, condition.Name, out var activeCondition))
            {
                return;
            }

            rollModifier += activeCondition.Amount;
            modifierTrends.Add(
                new TrendInfo(activeCondition.Amount, FeatureSourceType.Condition, condition.Name, condition));
        }


        public void OnAttackComputeModifier(
            RulesetCharacter myself,
            RulesetCharacter defender,
            BattleDefinitions.AttackProximity attackProximity,
            RulesetAttackMode attackMode,
            string effectName,
            ref ActionModifier attackModifier)
        {
            var condition = Get<ConditionDefinition>(ConditionVampiricBiteStrengthenedName);

            if (attackMode == null ||
                !myself.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, condition.Name, out var activeCondition))
            {
                return;
            }

            attackModifier.AttackRollModifier += activeCondition.Amount;
            attackModifier.AttacktoHitTrends.Add(
                new TrendInfo(activeCondition.Amount, FeatureSourceType.Condition, condition.Name, condition));
        }
    }

    //
    // Reborn (Ravenloft: The Horrors Within)
    //

    // one feature per damage type with the damage type in its title, so the Strange Endurance choice is readable
    private static FeatureDefinition RebornResist(string damageType, string name)
    {
        return FeatureDefinitionDamageAffinityBuilder
            .Create($"DamageAffinityReborn{name}Resistance{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetDamageAffinityType(DamageAffinityType.Resistance)
            .SetDamageType(damageType)
            .AddToDB();
    }

    private static void LoadReborn()
    {
        var powerPastLife = FeatureDefinitionPowerBuilder
            .Create($"PowerRebornKnowledgeFromAPastLife{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetUsesProficiencyBonus(ActivationTime.NoCost)
            .SetShowCasting(false)
            .AddToDB();

        powerPastLife.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new TryAlterOutcomeAttributeCheckPastLife(powerPastLife));

        var strangeEndurance = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSetRebornStrangeEndurance{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetMode(FeatureDefinitionFeatureSet.FeatureSetMode.Exclusion)
            .AddFeatureSet(
                RebornResist(DamageTypePoison, "Poison"),
                RebornResist(DamageTypeCold, "Cold"),
                RebornResist(DamageTypeNecrotic, "Necrotic"))
            .AddToDB();

        var race = NewRace(Human, "Reborn", true,
            MoveModeMove6,
            SenseNormalVision,
            Languages,
            Group("RebornEscapedDeath", FeatureDefinitionDeathSavingThrowAffinitys.DeathSavingThrowAffinityBeaconOfHope),
            Group("RebornEverlasting", FeatureDefinitionConditionAffinitys.ConditionAffinityElfFeyAncestrySleep),
            Group("RebornPastLifeSkill", FlexibleBackgroundsContext.SkillOne),
            powerPastLife,
            strangeEndurance);

        race.GuiPresentation.spriteReference = Sprites.GetSprite("Reborn2024", Resources.Reborn, 1024, 512);
    }

    private sealed class TryAlterOutcomeAttributeCheckPastLife(FeatureDefinitionPower powerPastLife)
        : ITryAlterOutcomeAttributeCheck
    {
        private const DieType DieType = RuleDefinitions.DieType.D6;
        private static readonly int MaxDieTypeValue = DiceMaxValue[(int)DieType];

        public IEnumerator OnTryAlterAttributeCheck(
            GameLocationBattleManager battleManager,
            int rawRoll,
            AbilityCheckData abilityCheckData,
            GameLocationCharacter defender,
            GameLocationCharacter helper)
        {
            var rulesetHelper = helper.RulesetCharacter;
            var usablePower = PowerProvider.Get(powerPastLife, rulesetHelper);

            if (helper != defender ||
                rawRoll == 0 ||
                abilityCheckData.AbilityCheckRollOutcome != RollOutcome.Failure ||
                abilityCheckData.AbilityCheckSuccessDelta + MaxDieTypeValue < 0 ||
                rulesetHelper.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            // any reaction within an attribute check flow must use the yielder as waiter
            yield return helper.MyReactToSpendPower(
                usablePower,
                helper,
                "RebornPastLifeCheck",
                "SpendPowerRebornPastLifeCheckDescription".Formatted(Category.Reaction, helper.Name),
                ReactionValidated,
                battleManager);

            yield break;

            void ReactionValidated()
            {
                var dieRoll = rulesetHelper.RollDie(DieType, RollContext.None, false, AdvantageType.None, out _, out _);
                var abilityCheckModifier = abilityCheckData.AbilityCheckActionModifier;

                abilityCheckModifier.AbilityCheckModifierTrends.Add(
                    new TrendInfo(dieRoll, FeatureSourceType.Power, powerPastLife.Name, powerPastLife)
                    {
                        dieType = DieType, dieFlag = TrendInfoDieFlag.None
                    });
                abilityCheckModifier.AbilityCheckModifier += dieRoll;
                abilityCheckData.AbilityCheckSuccessDelta += dieRoll;

                (ConsoleStyleDuplet.ParameterType, string) extra;

                if (abilityCheckData.AbilityCheckSuccessDelta >= 0)
                {
                    abilityCheckData.AbilityCheckRollOutcome = RollOutcome.Success;
                    extra = (ConsoleStyleDuplet.ParameterType.Positive, "Feedback/&RollCheckSuccessTitle");
                }
                else
                {
                    abilityCheckData.AbilityCheckRollOutcome = RollOutcome.Failure;
                    extra = (ConsoleStyleDuplet.ParameterType.Negative, "Feedback/&RollCheckFailureTitle");
                }

                rulesetHelper.LogCharacterUsedPower(
                    powerPastLife,
                    "Feedback/&RebornPastLifeCheckRoll",
                    extra:
                    [
                        (ConsoleStyleDuplet.ParameterType.Positive, dieRoll.ToString()),
                        extra
                    ]);
            }
        }
    }

    //
    // Aasimar, reuses the Malakh traits (Healing Hands, Light Bearer and Celestial Revelation are already 2024)
    //

    private static void LoadAasimar()
    {
        var race = NewRace(Human, "Aasimar", true,
            MoveModeMove6,
            SenseNormalVision,
            SenseDarkvision,
            Languages,
            Get<FeatureDefinitionFeatureSet>("FeatureSetMalakhDivineResistance"),
            Get<FeatureDefinitionCastSpell>("CastSpellMalakhMagic"),
            Get<FeatureDefinitionPower>("PowerMalakhHealingTouch"),
            Get<FeatureDefinition>("FeatureMalakhAngelicForm"));

        race.FeatureUnlocks.Add(
            new FeatureUnlockByLevel(Get<FeatureDefinition>("CustomInvocationPoolMalakhAngelicForm"), 3));

        WithSprite(race, Get<CharacterRaceDefinition>("RaceMalakh"));
    }

    //
    // Gnome
    //

    private static void LoadGnome()
    {
        var savingThrowCunning = FeatureDefinitionSavingThrowAffinityBuilder
            .Create($"SavingThrowAffinityGnomishCunning{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetAffinities(CharacterSavingThrowAffinity.Advantage, false,
                AttributeDefinitions.Intelligence, AttributeDefinitions.Wisdom, AttributeDefinitions.Charisma)
            .AddToDB();

        var parent = NewParent(Gnome, "Gnome",
            MoveModeMove6,
            SenseDarkvision,
            Lang("Gnome", "Gnomish", "Language_Gnomish"),
            savingThrowCunning);

        // Forest Gnome: Minor Illusion (Dancing Lights is the closest cantrip in the game) and Speak with Animals
        var castForest = FeatureDefinitionCastSpellBuilder
            .Create($"CastSpellGnomeForest{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetSpellCastingOrigin(FeatureDefinitionCastSpell.CastingOrigin.Race)
            .SetSpellCastingAbility(AttributeDefinitions.Intelligence)
            .SetSpellKnowledge(SpellKnowledge.FixedList)
            .SetSpellReadyness(SpellReadyness.AllKnown)
            .SetSlotsRecharge(RechargeRate.LongRest)
            .SetSlotsPerLevel(FirstLevelSlot())
            .SetReplacedSpells(1, 0)
            .SetKnownCantrips(1, 1, FeatureDefinitionCastSpellBuilder.CasterProgression.Flat)
            .SetSpellList(
                SpellListDefinitionBuilder
                    .Create($"SpellListGnomeForest{Suffix}")
                    .SetGuiPresentationNoContent(true)
                    .ClearSpells()
                    .SetSpellsAtLevel(0, SpellDefinitions.DancingLights)
                    .SetSpellsAtLevel(1, SpellDefinitions.AnimalFriendship)
                    .FinalizeSpells(true, 1)
                    .AddToDB())
            .AddToDB();

        NewSubrace(parent, Gnome, "GnomeForest", castForest);

        // Rock Gnome: Mending (Resistance stands in) and Prestidigitation (Sparkle)
        NewSubrace(parent, Gnome, "GnomeRock",
            FixedCast("GnomeRock", AttributeDefinitions.Intelligence,
                [SpellDefinitions.Sparkle, SpellDefinitions.Resistance]));
    }

    //
    // Goliath
    //

    private static void LoadGoliath()
    {
        var powerfulBuild = FeatureDefinitionEquipmentAffinityBuilder
            .Create(FeatureDefinitionEquipmentAffinitys.EquipmentAffinityFeatHauler,
                $"EquipmentAffinityGoliathPowerfulBuild{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var parent = NewParent(Get<CharacterRaceDefinition>("RaceOligath"), "Goliath",
            FeatureDefinitionMoveModes.MoveModeMove7,
            SenseNormalVision,
            Lang("Goliath", "Giant", "Language_Giant"),
            powerfulBuild);

        parent.FeatureUnlocks.Add(new FeatureUnlockByLevel(BuildLargeForm(), 5));

        var template = Get<CharacterRaceDefinition>("RaceOligath");

        RacesContext.RaceScaleMap[parent] = 7.6f / 6.4f;

        NewSubrace(parent, template, "GoliathCloud", BuildCloudsJaunt());
        NewSubrace(parent, template, "GoliathFire", BuildOnHitPower(
            "GoliathFire", "FireBurn", DamageTypeFire, DieType.D10, null));
        NewSubrace(parent, template, "GoliathFrost", BuildOnHitPower(
            "GoliathFrost", "FrostChill", DamageTypeCold, DieType.D6, BuildFrostSlow()));
        NewSubrace(parent, template, "GoliathHill", BuildOnHitPower(
            "GoliathHill", "HillTumble", DamageTypeBludgeoning, DieType.D1, ConditionDefinitions.ConditionProne));
        NewSubrace(parent, template, "GoliathStone", Get<FeatureDefinitionPower>("PowerOligathStoneEndurance"));
        NewSubrace(parent, template, "GoliathStorm", BuildStormsThunder());
    }

    private static FeatureDefinitionPower BuildLargeForm()
    {
        var abilityCheck = FeatureDefinitionAbilityCheckAffinityBuilder
            .Create($"AbilityCheckAffinityGoliathLargeForm{Suffix}")
            .SetGuiPresentationNoContent(true)
            .BuildAndSetAffinityGroups(CharacterAbilityCheckAffinity.Advantage,
                abilityProficiencyPairs: (AttributeDefinitions.Strength, string.Empty))
            .AddToDB();

        var movement = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinityGoliathLargeForm{Suffix}")
            .SetGuiPresentationNoContent(true)
            .SetBaseSpeedAdditiveModifier(2)
            .AddToDB();

        var condition = ConditionDefinitionBuilder
            .Create($"ConditionGoliathLargeForm{Suffix}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBullsStrength)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(abilityCheck, movement)
            .AddToDB();

        return FeatureDefinitionPowerBuilder
            .Create($"FeatureGoliathLargeForm{Suffix}")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerTraditionOpenHandWholenessOfBody)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .Build())
            .AddToDB();
    }

    private static FeatureDefinitionPower BuildCloudsJaunt()
    {
        var power = FeatureDefinitionPowerBuilder
            .Create($"PowerGoliathCloudsJaunt{Suffix}")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.DimensionDoor)
            .SetUsesProficiencyBonus(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Instantaneous)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.TeleportToDestination)
                            .Build())
                    .UseQuickAnimations()
                    .SetParticleEffectParameters(SpellDefinitions.DimensionDoor)
                    .Build())
            .AddToDB();

        return power;
    }

    private static ConditionDefinition BuildFrostSlow()
    {
        var movement = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinityGoliathFrostChill{Suffix}")
            .SetGuiPresentationNoContent(true)
            .SetBaseSpeedAdditiveModifier(-2)
            .AddToDB();

        return ConditionDefinitionBuilder
            .Create($"ConditionGoliathFrostChillSlow{Suffix}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHindered)
            .SetPossessive()
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(movement)
            .SetSpecialDuration(DurationType.Round, 1)
            .AddToDB();
    }

    // "activate, then your next hit" version of the giant boons: the power is spent when it is switched on
    private static FeatureDefinitionPower BuildOnHitPower(
        string race, string boon, string damageType, DieType dieType, ConditionDefinition appliedCondition)
    {
        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{race}{boon}{Suffix}")
            .SetGuiPresentationNoContent(true)
            .SetNotificationTag(boon)
            .SetSpecificDamageType(damageType)
            .SetDamageDice(dieType, dieType == DieType.D1 ? 0 : 1)
            .SetTriggerCondition(AdditionalDamageTriggerCondition.AlwaysActive)
            .SetFrequencyLimit(FeatureLimitedUsage.OnceInMyTurn)
            .SetAttackModeOnly()
            .AddToDB();

        if (appliedCondition != null)
        {
            additionalDamage.ConditionOperations.Add(new ConditionOperationDescription
            {
                operation = ConditionOperationDescription.ConditionOperation.Add,
                conditionDefinition = appliedCondition
            });
        }

        var tumble = appliedCondition == ConditionDefinitions.ConditionProne;
        var behaviorTumble = new PhysicalAttackFinishedByMeTumble();

        // the knock-prone boon needs no damage, so it is applied by a behavior when the attack hits instead
        var condition = tumble
            ? ConditionDefinitionBuilder
                .Create($"Condition{race}{boon}{Suffix}")
                .SetGuiPresentation($"Power{race}{boon}{Suffix}", Category.Feature,
                    ConditionDefinitions.ConditionDivineFavor)
                .SetPossessive()
                .SetConditionType(ConditionType.Beneficial)
                .SetFeatures(FeatureDefinitionBuilder
                    .Create($"Feature{race}{boon}{Suffix}")
                    .SetGuiPresentationNoContent(true)
                    .AddCustomSubFeatures(behaviorTumble)
                    .AddToDB())
                .AddToDB()
            : ConditionDefinitionBuilder
                .Create($"Condition{race}{boon}{Suffix}")
                .SetGuiPresentation($"Power{race}{boon}{Suffix}", Category.Feature,
                    ConditionDefinitions.ConditionDivineFavor)
                .SetPossessive()
                .SetConditionType(ConditionType.Beneficial)
                .SetFeatures(additionalDamage)
                .SetSpecialInterruptions(ConditionInterruption.AttacksAndDamages)
                .AddToDB();

        behaviorTumble.Boon = condition;

        return FeatureDefinitionPowerBuilder
            .Create($"Power{race}{boon}{Suffix}")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerDomainLawHolyRetribution)
            .SetUsesProficiencyBonus(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .Build())
            .AddToDB();
    }

    private sealed class PhysicalAttackFinishedByMeTumble : IPhysicalAttackFinishedByMe
    {
        internal ConditionDefinition Boon;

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
            var rulesetDefender = defender.RulesetCharacter;

            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                damageAmount <= 0 ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            // consumed on the first hit that deals damage, whatever the size of the target
            foreach (var condition in rulesetAttacker.AllConditionsForEnumeration
                         .Where(x => x.ConditionDefinition == Boon)
                         .ToArray())
            {
                rulesetAttacker.RemoveCondition(condition);
            }

            var size = rulesetDefender.SizeDefinition;

            if (size == CharacterSizeDefinitions.Huge || size == CharacterSizeDefinitions.Gargantuan)
            {
                yield break;
            }

            rulesetDefender.InflictCondition(
                ConditionDefinitions.ConditionProne.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfSourceTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.Guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                ConditionDefinitions.ConditionProne.Name,
                0,
                0,
                0);
        }
    }

    private static FeatureDefinitionPower BuildStormsThunder()
    {
        var power = FeatureDefinitionPowerBuilder
            .Create($"PowerGoliathStormsThunder{Suffix}")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerDomainLawHolyRetribution)
            .SetUsesProficiencyBonus(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeThunder, 1, DieType.D8))
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new PhysicalAttackFinishedOnMeStormsThunder(power));

        return power;
    }

    private sealed class PhysicalAttackFinishedOnMeStormsThunder(FeatureDefinitionPower powerStormsThunder)
        : IPhysicalAttackFinishedOnMe
    {
        public IEnumerator OnPhysicalAttackFinishedOnMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            var rulesetDefender = defender.RulesetCharacter;
            var usablePower = PowerProvider.Get(powerStormsThunder, rulesetDefender);

            if (damageAmount <= 0 ||
                !defender.CanReact() ||
                !defender.IsWithinRange(attacker, 12) ||
                !defender.CanPerceiveTarget(attacker) ||
                rulesetDefender.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            yield return defender.MyReactToUsePower(
                Id.PowerReaction,
                usablePower,
                [attacker],
                defender,
                "StormsThunder",
                battleManager: battleManager);
        }
    }

    //
    // Dragonborn
    //

    private static void LoadDragonborn()
    {
        var parent = NewParent(Dragonborn, "Dragonborn",
            MoveModeMove6,
            SenseDarkvision,
            Lang("Dragonborn", "Draconic", "Language_Draconic"),
            Get<FeatureDefinition>("FeatureDragonbornDraconicFlight"));

        parent.FeatureUnlocks.Add(
            new FeatureUnlockByLevel(Get<FeatureDefinitionFeatureSet>("FeatureSetDragonbornDraconicFlight"), 5));

        // the game ships a breath weapon for each of the five damage types, so each ancestry uses the matching one
        var breaths = new Dictionary<string, FeatureDefinitionPower>
        {
            { DamageTypeAcid, FeatureDefinitionPowers.PowerDragonbornBreathWeaponBlack },
            { DamageTypeLightning, FeatureDefinitionPowers.PowerDragonbornBreathWeaponBlue },
            { DamageTypeFire, FeatureDefinitionPowers.PowerDragonbornBreathWeaponGold },
            { DamageTypePoison, FeatureDefinitionPowers.PowerDragonbornBreathWeaponGreen },
            { DamageTypeCold, FeatureDefinitionPowers.PowerDragonbornBreathWeaponSilver }
        };

        (string name, string damage)[] ancestries =
        [
            ("Black", DamageTypeAcid), ("Blue", DamageTypeLightning), ("Green", DamageTypePoison),
            ("Red", DamageTypeFire), ("Silver", DamageTypeCold)
        ];

        foreach (var (name, damage) in ancestries)
        {
            var breath = FeatureDefinitionPowerBuilder
                .Create(breaths[damage], $"PowerDragonbornBreath{name}{Suffix}")
                .SetGuiPresentation(Category.Feature, breaths[damage].GuiPresentation.SpriteReference)
                .SetUsesProficiencyBonus(ActivationTime.Action)
                .AddToDB();

            NewSubrace(parent, Dragonborn, $"Dragonborn{name}", breath, Resist(damage));
        }
    }

    //
    // Elf
    //

    private static void LoadElf()
    {
        var keenSenses = FeatureDefinitionPointPoolBuilder
            .Create($"PointPoolElfKeenSenses{Suffix}")
            .SetGuiPresentation(Category.Feature)
            .SetPool(HeroDefinitions.PointsPoolType.Skill, 1)
            .RestrictChoices(SkillDefinitions.Insight, SkillDefinitions.Perception, SkillDefinitions.Survival)
            .AddToDB();

        var parent = NewParent(Elf, "Elf",
            SenseDarkvision,
            Lang("Elf", "Elvish", "Language_Elvish"),
            FeatureDefinitionFeatureSets.FeatureSetElfFeyAncestry,
            keenSenses,
            FeatureDefinitionCampAffinitys.CampAffinityElfTrance);

        // Drow
        WithSprite(NewSubrace(parent, ElfHigh, "ElfDrow",
            MoveModeMove6,
            SenseSuperiorDarkvision,
            FixedCast("ElfDrow", AttributeDefinitions.Charisma, [SpellDefinitions.DancingLights],
                SpellDefinitions.FaerieFire, SpellDefinitions.Darkness)), SubraceDarkelfBuilder.SubraceDarkelf);

        // High Elf: Prestidigitation (Sparkle) and a Wizard cantrip of choice
        NewSubrace(parent, ElfHigh, "ElfHigh",
            [
                MoveModeMove6,
                FixedCast("ElfHigh", AttributeDefinitions.Intelligence, [SpellDefinitions.Sparkle],
                    SpellDefinitions.DetectMagic, SpellDefinitions.MistyStep),
                .. ChoiceCast("ElfHigh", AttributeDefinitions.Intelligence, SpellListDefinitions.SpellListWizard,
                    SpellDefinitions.DetectMagic, SpellDefinitions.MistyStep)
            ]);

        // Wood Elf: speed 35, Druidcraft (Guidance stands in) and a Druid cantrip of choice
        WithSprite(NewSubrace(parent, ElfHigh, "ElfWood",
            [
                MoveModeMove7,
                FixedCast("ElfWood", AttributeDefinitions.Wisdom, [SpellDefinitions.Guidance],
                    SpellDefinitions.Longstrider, SpellDefinitions.PassWithoutTrace),
                .. ChoiceCast("ElfWood", AttributeDefinitions.Wisdom, SpellListDefinitions.SpellListDruid,
                    SpellDefinitions.Longstrider, SpellDefinitions.PassWithoutTrace)
            ]), ElfSylvan);

        // Lorwyn Elf: Thorn Whip and a Druid cantrip of choice
        WithSprite(NewSubrace(parent, ElfHigh, "ElfLorwyn",
            [
                MoveModeMove6,
                FixedCast("ElfLorwyn", AttributeDefinitions.Wisdom, [Get<SpellDefinition>("ThornyVines")],
                    SpellDefinitions.Command, SpellDefinitions.Silence),
                .. ChoiceCast("ElfLorwyn", AttributeDefinitions.Wisdom, SpellListDefinitions.SpellListDruid,
                    SpellDefinitions.Command, SpellDefinitions.Silence)
            ]), ElfSylvan);
    }

    //
    // Tiefling
    //

    private static void LoadTiefling()
    {
        var parent = NewParent(Tiefling, "Tiefling",
            MoveModeMove6,
            SenseDarkvision,
            Lang("Tiefling", "Infernal", "Language_Infernal"));

        // Thaumaturgy is not in the game, Sparkle stands in for it
        NewSubrace(parent, Tiefling, "TieflingAbyssal",
            Resist(DamageTypePoison),
            FixedCast("TieflingAbyssal", AttributeDefinitions.Charisma,
                [SpellDefinitions.PoisonSpray, SpellDefinitions.Sparkle],
                Get<SpellDefinition>("RayOfSickness"), SpellDefinitions.HoldPerson));

        NewSubrace(parent, Tiefling, "TieflingChthonic",
            Resist(DamageTypeNecrotic),
            FixedCast("TieflingChthonic", AttributeDefinitions.Charisma,
                [SpellDefinitions.ChillTouch, SpellDefinitions.Sparkle],
                SpellDefinitions.FalseLife, SpellDefinitions.RayOfEnfeeblement));

        NewSubrace(parent, Tiefling, "TieflingInfernal",
            Resist(DamageTypeFire),
            FixedCast("TieflingInfernal", AttributeDefinitions.Charisma,
                [SpellDefinitions.FireBolt, SpellDefinitions.Sparkle],
                SpellDefinitions.HellishRebuke, SpellDefinitions.Darkness));
    }
}
