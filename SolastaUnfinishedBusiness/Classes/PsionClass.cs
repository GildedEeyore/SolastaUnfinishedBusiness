using System;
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
using SolastaUnfinishedBusiness.Validators;
using SolastaUnfinishedBusiness.CustomUI;
using Resources = SolastaUnfinishedBusiness.Properties.Resources;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterClassDefinitions;

namespace SolastaUnfinishedBusiness.Classes;

internal static class PsionClass
{
    internal const string ClassName = "Psion";

    // mod spells that are added to the Psion spell list when SpellsContext registers them
    internal static readonly HashSet<string> ModSpellNames =
    [
        // cantrips
        "BladeWard", "MageHand", "MindSpike", "TelekineticFling",
        // level 1
        "CommandSpell", "DissonantWhispers", "Sanctuary", "LifeSiphon",
        // level 2
        "CrownOfMadness", "EctoplasmicTrail", "EgoWhip", "EnlargeReduce", "MindSpikeSpell", "MirrorImage", "PsychicWhip",
        // level 3
        "BleedingDarkness", "EnemiesAbound", "IntellectFortress", "SummonAstralEntity", "TelekineticCrush",
        // level 4
        "Compulsion", "LifeInversionField", "Polymorph", "PsychicLance",
        // level 5
        "SynapticStatic", "Telekinesis",
        // level 6
        "MentalPrison", "GreaterPsionicBlast", "ThoughtForm",
        // level 7
        "PowerWordFortify", "ReverseGravity",
        // level 8
        "AbiDalzimHorridWilting", "Glibness", "MindBlank",
        // level 9
        "Foresight", "PowerWordHeal", "PowerWordKill", "PsychicScream", "Shapechange", "TimeStop", "Weird"
    ];

    private static readonly int[] PreparedSpells =
        [4, 5, 6, 7, 9, 10, 11, 12, 14, 15, 16, 16, 17, 17, 18, 18, 19, 20, 21, 22];

    private static SpellListDefinition _spellList;
    private static FeatureDefinitionCastSpell _spellCasting;

    internal static CharacterClassDefinition Class { get; private set; }

    internal static FeatureDefinitionSubclassChoice SubclassChoice { get; } = FeatureDefinitionSubclassChoiceBuilder
        .Create("SubclassChoicePsion")
        .SetGuiPresentation("PsionSubclass", Category.Subclass)
        .SetSubclassSuffix("PsionSubclass")
        .SetFilterByDeity(false)
        .AddToDB();

    // the pool of Psionic Energy Dice. It is hidden and every die-spending feature draws from it
    internal static FeatureDefinitionPower PowerPsionicEnergyDice { get; } = FeatureDefinitionPowerBuilder
        .Create("PowerPsionicEnergyDice")
        .SetGuiPresentation(Category.Feature, hidden: true)
        .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest, 1, 4)
        .AddCustomSubFeatures(HasModifiedUses.Marker, ModifyPowerVisibility.Hidden)
        .AddToDB();

    internal static SpellListDefinition SpellList => _spellList ??= BuildSpellList();
    internal static FeatureDefinitionCastSpell SpellCasting => _spellCasting ??= BuildSpellCasting();

    internal static void Build()
    {
        // shows the remaining Psionic Energy Dice next to the portrait, like the Sorcery Points
        PowerPsionicEnergyDice.AddCustomSubFeatures(new PowerPortraitPointPool(
            PowerPsionicEnergyDice, Sprites.GetSprite("PsionPictogram", Resources.PsionPictogram, 64)));

        var builder = CharacterClassDefinitionBuilder
            .Create(ClassName)
            .SetGuiPresentation(Category.Class, Sprites.GetSprite(ClassName, Resources.Psion, 1024, 576), hidden: true)
            .SetAnimationId(AnimationDefinitions.ClassAnimationId.Wizard)
            .SetPictogram(Sprites.GetSprite("PsionPictogram", Resources.PsionPictogram, 128));

        Wizard.personalityFlagOccurences
            .ForEach(fo => builder.AddPersonality(fo.personalityFlag, fo.weight));

        builder
            .SetAbilityScorePriorities(
                AttributeDefinitions.Intelligence,
                AttributeDefinitions.Constitution,
                AttributeDefinitions.Dexterity,
                AttributeDefinitions.Wisdom,
                AttributeDefinitions.Strength,
                AttributeDefinitions.Charisma)
            .AddSkillPreferences(
                SkillDefinitions.Arcana,
                SkillDefinitions.Investigation,
                SkillDefinitions.Insight,
                SkillDefinitions.Perception,
                SkillDefinitions.Persuasion,
                SkillDefinitions.Intimidation,
                SkillDefinitions.Medecine)
            .AddToolPreferences(ToolTypeDefinitions.ScrollKitType)
            .SetBattleAI(DecisionPackageDefinitions.DefaultMeleeWithBackupRangeDecisions)
            .SetIngredientGatheringOdds(Wizard.IngredientGatheringOdds)
            .SetHitDice(DieType.D6)
            .AddEquipmentRow(
                new List<CharacterClassDefinition.HeroEquipmentOption>
                {
                    EquipmentOptionsBuilder.Option(ItemDefinitions.Spear,
                        EquipmentDefinitions.OptionWeaponSimpleChoice, 1)
                },
                new List<CharacterClassDefinition.HeroEquipmentOption>
                {
                    EquipmentOptionsBuilder.Option(ItemDefinitions.Dagger,
                        EquipmentDefinitions.OptionWeaponSimpleChoice, 1),
                    EquipmentOptionsBuilder.Option(ItemDefinitions.Dagger,
                        EquipmentDefinitions.OptionWeaponSimpleChoice, 1)
                })
            .AddEquipmentRow(
                EquipmentOptionsBuilder.Option(ItemDefinitions.LightCrossbow,
                    EquipmentDefinitions.OptionWeapon, 1),
                EquipmentOptionsBuilder.Option(ItemDefinitions.Bolt,
                    EquipmentDefinitions.OptionAmmoPack, 1))
            .AddEquipmentRow(
                new List<CharacterClassDefinition.HeroEquipmentOption>
                {
                    EquipmentOptionsBuilder.Option(ItemDefinitions.ComponentPouch,
                        EquipmentDefinitions.OptionFocus, 1)
                },
                new List<CharacterClassDefinition.HeroEquipmentOption>
                {
                    EquipmentOptionsBuilder.Option(ItemDefinitions.ComponentPouch_Belt,
                        EquipmentDefinitions.OptionFocus, 1)
                },
                new List<CharacterClassDefinition.HeroEquipmentOption>
                {
                    EquipmentOptionsBuilder.Option(ItemDefinitions.ComponentPouch_Bracers,
                        EquipmentDefinitions.OptionFocus, 1)
                })
            .AddEquipmentRow(
                new List<CharacterClassDefinition.HeroEquipmentOption>
                {
                    EquipmentOptionsBuilder.Option(ItemDefinitions.DungeoneerPack,
                        EquipmentDefinitions.OptionStarterPack, 1)
                },
                new List<CharacterClassDefinition.HeroEquipmentOption>
                {
                    EquipmentOptionsBuilder.Option(ItemDefinitions.ExplorerPack,
                        EquipmentDefinitions.OptionStarterPack, 1)
                })

            // Weapons
            .AddFeaturesAtLevel(
                1, FeatureDefinitionProficiencyBuilder
                    .Create("ProficiencyPsionWeapon")
                    .SetGuiPresentation(Category.Feature, "Feature/&WeaponTrainingShortDescription")
                    .SetProficiencies(ProficiencyType.Weapon, EquipmentDefinitions.SimpleWeaponCategory)
                    .AddToDB())

            // Saves
            .AddFeaturesAtLevel(
                1, FeatureDefinitionProficiencyBuilder
                    .Create("ProficiencyPsionSavingThrow")
                    .SetGuiPresentation("SavingThrowProficiency", Category.Feature)
                    .SetProficiencies(ProficiencyType.SavingThrow,
                        AttributeDefinitions.Intelligence,
                        AttributeDefinitions.Wisdom)
                    .AddToDB())

            // Skills
            .AddFeaturesAtLevel(
                1, FeatureDefinitionPointPoolBuilder
                    .Create("PointPoolPsionSkills")
                    .SetGuiPresentation(Category.Feature, "Feature/&SkillGainChoicesPluralDescription")
                    .SetPool(HeroDefinitions.PointsPoolType.Skill, 2)
                    .RestrictChoices(
                        SkillDefinitions.Arcana,
                        SkillDefinitions.Insight,
                        SkillDefinitions.Intimidation,
                        SkillDefinitions.Investigation,
                        SkillDefinitions.Medecine,
                        SkillDefinitions.Perception,
                        SkillDefinitions.Persuasion)
                    .AddToDB())

            // Level 1
            .AddFeaturesAtLevel(1, SpellCasting, BuildPsionicPower(), BuildTelekineticPropel())

            // Level 2
            .AddFeaturesAtLevel(2, BuildDisciplineLearn(2, 2))

            // Level 3
            .AddFeaturesAtLevel(3, SubclassChoice)

            // Level 4, 8, 12, 16 and 19 (Epic Boon is a feat choice)
            .AddFeaturesAtLevel(4, FeatureDefinitionFeatureSets.FeatureSetAbilityScoreChoice)
            .AddFeaturesAtLevel(8, FeatureDefinitionFeatureSets.FeatureSetAbilityScoreChoice)
            .AddFeaturesAtLevel(12, FeatureDefinitionFeatureSets.FeatureSetAbilityScoreChoice)
            .AddFeaturesAtLevel(16, FeatureDefinitionFeatureSets.FeatureSetAbilityScoreChoice)
            .AddFeaturesAtLevel(19, FeatureDefinitionFeatureSets.FeatureSetAbilityScoreChoice)

            // Level 5
            .AddFeaturesAtLevel(5, BuildDiceIncrease(5), BuildDisciplineLearn(5, 1), BuildPsionicRestoration())

            // Level 9
            .AddFeaturesAtLevel(9, BuildDiceIncrease(9))

            // Level 10
            .AddFeaturesAtLevel(10, BuildDisciplineLearn(10, 1))

            // Level 13
            .AddFeaturesAtLevel(13, BuildDiceIncrease(13), BuildDisciplineLearn(13, 1))

            // Level 17
            .AddFeaturesAtLevel(17, BuildDiceIncrease(17), BuildDisciplineLearn(17, 1))

            // Level 18
            .AddFeaturesAtLevel(18, BuildPsionicReserves());

        var unlearn = CustomInvocationPoolDefinitionBuilder
            .Create("InvocationPoolPsionUnlearnDiscipline")
            .SetGuiPresentationNoContent(true)
            .Setup(InvocationPoolTypeCustom.Pools.PsionicDiscipline, 1, true)
            .AddToDB();

        for (var i = 3; i <= 20; i++)
        {
            builder.AddFeaturesAtLevel(i, unlearn);
        }

        builder.SetVocalSpellSemeClass(VocalSpellSemeClass.Arcana);

        PsionDisciplines.Build();

        Class = builder.AddToDB();
    }

    // mod spells only exist after SpellsContext loads, so subclass spells are completed on late load
    internal static void AddLateAutoPreparedSpells(
        FeatureDefinitionAutoPreparedSpells feature, params (int level, string spellName)[] spells)
    {
        foreach (var (level, spellName) in spells)
        {
            if (!TryGetDefinition<SpellDefinition>(spellName, out var spell))
            {
                Main.Error($"PsionClass: could not find spell {spellName}");

                continue;
            }

            var group = feature.AutoPreparedSpellsGroups.Find(x => x.ClassLevel == level);

            if (group == null)
            {
                feature.AutoPreparedSpellsGroups.Add(
                    new FeatureDefinitionAutoPreparedSpells.AutoPreparedSpellsGroup
                    {
                        ClassLevel = level, SpellsList = [spell]
                    });
            }
            else
            {
                group.SpellsList.Add(spell);
            }
        }

        feature.AutoPreparedSpellsGroups.Sort((a, b) => a.ClassLevel.CompareTo(b.ClassLevel));

        // list the expanded spells by spell level
        foreach (var group in feature.AutoPreparedSpellsGroups)
        {
            group.SpellsList = group.SpellsList.OrderBy(x => x.SpellLevel).ThenBy(x => x.FormatTitle()).ToList();
        }
    }

    // a power that casts the spell without a spell slot by expending Psionic Energy Dice
    internal static FeatureDefinitionPowerSharedPool BuildSpellPower(
        string name, SpellDefinition spell, int dice, int durationMinutes, int radiusCells = 0)
    {
        var builder = EffectDescriptionBuilder.Create(spell.EffectDescription);

        builder.SetDurationData(DurationType.Minute, durationMinutes);

        var effect = builder.Build();

        if (radiusCells > 0)
        {
            effect.targetParameter = radiusCells;
        }

        if (effect.HasSavingThrow)
        {
            effect.difficultyClassComputation = EffectDifficultyClassComputation.AbilityScoreAndProficiency;
            effect.savingThrowDifficultyAbility = AttributeDefinitions.Intelligence;
        }

        return FeatureDefinitionPowerSharedPoolBuilder
            .Create(name)
            .SetGuiPresentation(Category.Feature, spell)
            .SetSharedPool(ActivationTime.Action, PowerPsionicEnergyDice, dice)
            .SetEffectDescription(effect)
            .AddToDB();
    }

    internal static DieType GetDieType(RulesetCharacter character)
    {
        var level = character.GetClassLevel(Class);

        return level switch
        {
            >= 17 => DieType.D12,
            >= 11 => DieType.D10,
            >= 5 => DieType.D8,
            _ => DieType.D6
        };
    }

    internal static int RollPsionicDice(RulesetCharacter character, int count, string title)
    {
        var dieType = GetDieType(character);
        var total = 0;

        for (var i = 0; i < count; i++)
        {
            var roll = RollDie(dieType, AdvantageType.None, out _, out _);

            character.ShowDieRoll(dieType, roll, title: title);
            total += roll;
        }

        return total;
    }

    internal static int GetIntModifier(RulesetCharacter character)
    {
        return AttributeDefinitions.ComputeAbilityScoreModifier(
            character.TryGetAttributeValue(AttributeDefinitions.Intelligence));
    }

    // true if the action is a Psion spell, optionally restricted to some schools of magic
    // called on RulesetCharacter.IsComponentVerbalValid, IsComponentSomaticValid and IsComponentMaterialValid
    // Psionic Spellcasting: Psion spells can be cast without Verbal, Somatic or Material components
    internal static void ValidatePsionicSpellcasting(
        RulesetCharacter caster, SpellDefinition spell, bool isMaterial, ref bool result, ref string failure)
    {
        if (result ||
            caster.GetClassSpellRepertoire(Class)?.HasKnowledgeOfSpell(spell) != true)
        {
            return;
        }

        // costly or consumed material components are still required
        if (isMaterial &&
            spell.MaterialComponentType == MaterialComponentType.Specific &&
            (spell.SpecificMaterialComponentCostGp > 0 || spell.SpecificMaterialComponentConsumed))
        {
            return;
        }

        result = true;
        failure = string.Empty;
    }

    internal static bool IsPsionSpell(
        CharacterAction action, out RulesetEffectSpell activeSpell, params string[] schools)
    {
        activeSpell = null;

        if (action is not CharacterActionCastSpell actionCastSpell ||
            actionCastSpell.Countered ||
            actionCastSpell.ExecutionFailed)
        {
            return false;
        }

        activeSpell = actionCastSpell.ActiveSpell;

        return activeSpell?.SpellRepertoire?.SpellCastingFeature == SpellCasting &&
               (schools.Length == 0 || schools.Contains(activeSpell.SchoolOfMagic));
    }

    // asks how many Psionic Energy Dice to expend (up to max) and expends them
    internal static IEnumerator PromptPsionicDice(
        GameLocationCharacter character,
        GameLocationCharacter waiter,
        string descriptionKey,
        int max,
        Action<int> diceExpended,
        GameLocationBattleManager battleManager = null,
        params string[] arguments)
    {
        var rulesetCharacter = character.RulesetCharacter;
        var remaining = rulesetCharacter.GetRemainingPowerUses(PowerPsionicEnergyDice);

        max = Math.Min(max, remaining);

        if (max <= 0)
        {
            yield break;
        }

        var options = new List<(string label, bool available)>
        {
            (Gui.Localize("Reaction/&CustomReactionPsionicDisciplineZeroDice"), true)
        };

        for (var i = 1; i <= max; i++)
        {
            options.Add(("CustomReactionPsionicDisciplineDice".Formatted(Category.Reaction, i.ToString()), true));
        }

        var count = 0;

        yield return character.MyReactToSelectOption(
            waiter,
            "PsionicDiscipline",
            descriptionKey.Formatted(Category.Reaction, arguments),
            options,
            option => count = option,
            battleManager: battleManager);

        if (count <= 0)
        {
            yield break;
        }

        rulesetCharacter.UpdateUsageForPower(PowerPsionicEnergyDice, count);
        diceExpended(count);
    }

    #region Spell list

    private static SpellListDefinition BuildSpellList()
    {
        // only spells that exist in the base game are listed here. spells added by this mod are added
        // to the list by SpellsContext (see ModSpellNames)
        return SpellListDefinitionBuilder
            .Create("SpellListPsion")
            .SetGuiPresentationNoContent(true)
            .ClearSpells()
            .SetSpellsAtLevel(0,
                SpellDefinitions.DancingLights,
                SpellDefinitions.Light,
                SpellDefinitions.TrueStrike)
            .SetSpellsAtLevel(1,
                SpellDefinitions.AnimalFriendship,
                SpellDefinitions.CharmPerson,
                SpellDefinitions.ComprehendLanguages,
                SpellDefinitions.DetectMagic,
                SpellDefinitions.FeatherFall,
                SpellDefinitions.HideousLaughter,
                SpellDefinitions.Identify,
                SpellDefinitions.Jump,
                SpellDefinitions.Longstrider,
                SpellDefinitions.MageArmor,
                SpellDefinitions.Shield,
                SpellDefinitions.Sleep,
                SpellDefinitions.Thunderwave)
            .SetSpellsAtLevel(2,
                SpellDefinitions.Blindness,
                SpellDefinitions.CalmEmotions,
                SpellDefinitions.EnhanceAbility,
                SpellDefinitions.HeatMetal,
                SpellDefinitions.HoldPerson,
                SpellDefinitions.Invisibility,
                SpellDefinitions.Knock,
                SpellDefinitions.Levitate,
                SpellDefinitions.SeeInvisibility,
                SpellDefinitions.Shatter,
                SpellDefinitions.Silence)
            .SetSpellsAtLevel(3,
                SpellDefinitions.BestowCurse,
                SpellDefinitions.DispelMagic,
                SpellDefinitions.Fear,
                SpellDefinitions.Fly,
                SpellDefinitions.HypnoticPattern,
                SpellDefinitions.Tongues)
            .SetSpellsAtLevel(4,
                SpellDefinitions.Banishment,
                SpellDefinitions.Confusion,
                SpellDefinitions.DimensionDoor,
                SpellDefinitions.FreedomOfMovement,
                SpellDefinitions.GreaterInvisibility,
                SpellDefinitions.PhantasmalKiller)
            .SetSpellsAtLevel(5,
                SpellDefinitions.DominatePerson,
                SpellDefinitions.HoldMonster)
            .SetSpellsAtLevel(6,
                SpellDefinitions.BladeBarrier,
                SpellDefinitions.Disintegrate,
                GetDefinition<SpellDefinition>("Eyebite"),
                SpellDefinitions.TrueSeeing)
            .SetSpellsAtLevel(7)
            .SetSpellsAtLevel(8,
                GetDefinition<SpellDefinition>("DominateMonster"),
                SpellDefinitions.Maze,
                SpellDefinitions.PowerWordStun)
            .SetSpellsAtLevel(9)
            .FinalizeSpells(maxLevel: 9)
            .AddToDB();
    }

    private static FeatureDefinitionCastSpell BuildSpellCasting()
    {
        var castSpell = FeatureDefinitionCastSpellBuilder
            .Create("CastSpellsPsion")
            .SetGuiPresentation(Category.Feature)
            .SetSpellCastingOrigin(FeatureDefinitionCastSpell.CastingOrigin.Class)
            .SetFocusType(EquipmentDefinitions.FocusType.Universal)
            .SetSpellCastingAbility(AttributeDefinitions.Intelligence)
            .SetSpellList(SpellList)
            .SetSpellKnowledge(SpellKnowledge.Selection)
            .SetSpellReadyness(SpellReadyness.AllKnown)
            .SetSlotsRecharge(RechargeRate.LongRest)
            .SetReplacedSpells(1, 1)
            .SetKnownCantrips(2, 1, FeatureDefinitionCastSpellBuilder.CasterProgression.Full)
            .SetSlotsPerLevel(FeatureDefinitionCastSpellBuilder.CasterProgression.Full)
            .AddToDB();

        castSpell.KnownSpells.SetRange(PreparedSpells);

        return castSpell;
    }

    #endregion

    #region Psionic Power

    private static FeatureDefinitionFeatureSet BuildPsionicPower()
    {
        // regain one expended Psionic Energy Die after a short rest. A long rest restores all of them
        const string POWER_NAME = "PowerPsionRegainDie";

        RestActivityDefinitionBuilder
            .Create("RestActivityPsionRegainDie")
            .SetGuiPresentation(POWER_NAME, Category.Feature)
            .AddCustomSubFeatures(new ValidateRestActivity(false, false))
            .SetRestData(
                RestDefinitions.RestStage.AfterRest,
                RestType.ShortRest,
                RestActivityDefinition.ActivityCondition.CanUsePower,
                PowerBundleContext.UseCustomRestPowerFunctorName,
                POWER_NAME)
            .AddToDB();

        var powerRegainDie = FeatureDefinitionPowerBuilder
            .Create(POWER_NAME)
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite("PsionRecovery", Resources.PsionRecovery, 128))
            .SetUsesFixed(ActivationTime.Rest, RechargeRate.ShortRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, new PowerOrSpellFinishedByMeRegainDie())
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetPsionPsionicPower")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(PowerPsionicEnergyDice, powerRegainDie)
            .AddToDB();
    }

    private static FeatureDefinitionPowerUseModifier BuildDiceIncrease(int level)
    {
        return FeatureDefinitionPowerUseModifierBuilder
            .Create($"PowerUseModifierPsionEnergyDice{level:00}")
            .SetGuiPresentationNoContent(true)
            .SetFixedValue(PowerPsionicEnergyDice, 2)
            .AddToDB();
    }

    private static FeatureDefinitionFeatureSet BuildPsionicRestoration()
    {
        var powerRestoration = FeatureDefinitionPowerBuilder
            .Create("PowerPsionPsionicRestoration")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite("PsionRestoration", Resources.PsionRestoration, 128))
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddCustomSubFeatures(new PowerOrSpellFinishedByMeRestoration())
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetPsionPsionicRestoration")
            .SetGuiPresentation("PowerPsionPsionicRestoration", Category.Feature)
            .AddFeatureSet(powerRestoration)
            .AddToDB();
    }

    private static FeatureDefinition BuildPsionicReserves()
    {
        return FeatureDefinitionBuilder
            .Create("FeaturePsionPsionicReserves")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new CharacterBattleStartedPsionicReserves())
            .AddToDB();
    }

    private static FeatureDefinitionCustomInvocationPool BuildDisciplineLearn(int level, int points)
    {
        return CustomInvocationPoolDefinitionBuilder
            .Create($"InvocationPoolPsionDisciplineLearn{level:00}")
            .SetGuiPresentation($"InvocationPoolPsionicDisciplineLearn{points}", Category.Feature)
            .Setup(InvocationPoolTypeCustom.Pools.PsionicDiscipline, points)
            .AddToDB();
    }

    private sealed class PowerOrSpellFinishedByMeRegainDie : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            action.ActingCharacter.RulesetCharacter.UpdateUsageForPower(PowerPsionicEnergyDice, -1);

            yield break;
        }
    }

    private sealed class PowerOrSpellFinishedByMeRestoration : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            // the usage update clamps to the maximum so this restores every die
            action.ActingCharacter.RulesetCharacter.UpdateUsageForPower(PowerPsionicEnergyDice, -100);

            yield break;
        }
    }

    private sealed class CharacterBattleStartedPsionicReserves : ICharacterBattleStartedListener
    {
        public void OnCharacterBattleStarted(GameLocationCharacter locationCharacter, bool surprise)
        {
            var rulesetCharacter = locationCharacter.RulesetCharacter;
            var missing = 4 - rulesetCharacter.GetRemainingPowerUses(PowerPsionicEnergyDice);

            if (missing > 0)
            {
                rulesetCharacter.UpdateUsageForPower(PowerPsionicEnergyDice, -missing);
            }
        }
    }

    #endregion

    #region Telekinetic Propel

    private static FeatureDefinitionFeatureSet BuildTelekineticPropel()
    {
        var powers = new List<FeatureDefinition>
        {
            BuildPropelPower("PowerPsionPropelPush", false, false),
            BuildPropelPower("PowerPsionPropelPull", true, false),
            BuildPropelPower("PowerPsionPropelPushDie", false, true),
            BuildPropelPower("PowerPsionPropelPullDie", true, true)
        };

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetPsionTelekineticPropel")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet([.. powers])
            .AddToDB();
    }

    internal static FeatureDefinitionPower BuildPropelPower(string name, bool pull, bool useDie,
        bool noPoolCost = false)
    {
        var effect = EffectDescriptionBuilder
            .Create()
            .SetTargetingData(Side.All, RangeType.Distance, 6, TargetType.IndividualsUnique)
            .ExcludeCaster()
            .SetSavingThrowData(true, AttributeDefinitions.Strength, true,
                EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Intelligence, 8)
            .SetEffectForms(
                EffectFormBuilder
                    .Create()
                    .HasSavingThrow(EffectSavingThrowType.Negates)
                    .SetMotionForm(
                        pull ? MotionForm.MotionType.DragToOrigin : MotionForm.MotionType.PushFromOrigin, 1)
                    .Build())
            .SetParticleEffectParameters(SpellDefinitions.MistyStep)
            .UseQuickAnimations()
            .Build();

        var propelSprite = pull
            ? Sprites.GetSprite("PsionPropelPull", Resources.PsionPropelPull, 128)
            : Sprites.GetSprite("PsionPropelPush", Resources.PsionPropelPush, 128);

        FeatureDefinitionPower power;

        if (useDie)
        {
            power = FeatureDefinitionPowerSharedPoolBuilder
                .Create(name)
                .SetGuiPresentation(Category.Feature, propelSprite)
                .SetSharedPool(ActivationTime.BonusAction, PowerPsionicEnergyDice)
                .SetEffectDescription(effect)
                .AddToDB();

            power.AddCustomSubFeatures(new ModifyEffectDescriptionPropelDie(power));
        }
        else
        {
            power = FeatureDefinitionPowerBuilder
                .Create(name)
                .SetGuiPresentation(Category.Feature, propelSprite)
                .SetUsesFixed(ActivationTime.BonusAction)
                .SetEffectDescription(effect)
                .AddToDB();
        }

        return power;
    }

    // distance moved is 5 feet times the number rolled. A fixed average is used as dice are rolled by the game
    private sealed class ModifyEffectDescriptionPropelDie(FeatureDefinitionPower power) : IModifyEffectDescription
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
            var faces = DiceMaxValue[(int)GetDieType(character)];

            effectDescription.EffectForms[0].MotionForm.distance = (faces + 1) / 2;

            return effectDescription;
        }
    }

    #endregion
}
