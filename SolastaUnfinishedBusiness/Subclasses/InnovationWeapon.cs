using System.Collections;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static ActionDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Subclasses.CommonBuilders;

namespace SolastaUnfinishedBusiness.Subclasses;

[UsedImplicitly]
public sealed class InnovationWeapon : AbstractSubclass
{
    private const string SteelDefenderTag = "SteelDefender";
    private const string CommandSteelDefenderCondition = "ConditionInventorWeaponSteelDefenerCommand";
    private const string SummonSteelDefenderPower = "PowerInnovationWeaponSummonSteelDefender";
    private const string SummonAdvancedSteelDefenderPower = "PowerInnovationWeaponSummonAdvancedSteelDefender";

    public InnovationWeapon()
    {
        var steelDefenderFeatureSet =
            BuildSteelDefenderFeatureSet(out var steelDefenderPower, out var steelDefenderMonster);

        var arcaneJolt = BuildArcaneJolt();
        var restorativeEnergy = BuildRestorativeEnergy(arcaneJolt);
        var rendCommand = BuildForgoAttackCommand();

        // the Steel Defender can also trigger Arcane Jolt when it hits
        steelDefenderMonster.Features.Add(BuildDefenderJolt(arcaneJolt, false));
        steelDefenderMonster.Features.Add(BuildDefenderJolt(arcaneJolt, true));

        Subclass = CharacterSubclassDefinitionBuilder
            .Create("InnovationWeapon")
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite("InventorWeapon", Resources.InventorWeapon, 256))
            .AddFeaturesAtLevel(3, BuildBattleReady(), BuildAutoPreparedSpells(), steelDefenderFeatureSet)
            .AddFeaturesAtLevel(5, AttributeModifierCasterFightingExtraAttack, rendCommand)
            .AddFeaturesAtLevel(9, arcaneJolt, restorativeEnergy)
            .AddFeaturesAtLevel(15, BuildImprovedDefenderFeatureSet(steelDefenderPower, steelDefenderMonster))
            .AddToDB();
    }

    internal override CharacterSubclassDefinition Subclass { get; }
    internal override CharacterClassDefinition Klass => InventorClass.Class;
    internal override FeatureDefinitionSubclassChoice SubclassChoice => InventorClass.SubclassChoice;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static FeatureDefinitionProficiency BuildBattleReady()
    {
        return FeatureDefinitionProficiencyBuilder
            .Create("ProficiencyInnovationWeaponBattleReady")
            .SetGuiPresentation(Category.Feature)
            .SetProficiencies(ProficiencyType.Weapon, EquipmentDefinitions.MartialWeaponCategory)
            .AddCustomSubFeatures(
                new CanUseAttribute(AttributeDefinitions.Intelligence, ValidatorsWeapon.IsMagical))
            .AddToDB();
    }

    private static FeatureDefinitionAutoPreparedSpells BuildAutoPreparedSpells()
    {
        return FeatureDefinitionAutoPreparedSpellsBuilder
            .Create("AutoPreparedSpellsInnovationWeapon")
            .SetGuiPresentation(Category.Feature)
            .SetSpellcastingClass(InventorClass.Class)
            .SetAutoTag("InventorWeaponsmith")
            .AddPreparedSpellGroup(3, Heroism, Shield)
            .AddPreparedSpellGroup(5, BrandingSmite, SpiritualWeapon)
            .AddPreparedSpellGroup(9, RemoveCurse, BeaconOfHope)
            .AddPreparedSpellGroup(13, FireShield, DeathWard)
            .AddPreparedSpellGroup(17, MassCureWounds, SpellsContext.Telekinesis)
            .AddToDB();
    }

    private static FeatureDefinitionFeatureSet BuildSteelDefenderFeatureSet(
        out FeatureDefinitionPower steelDefenderPower,
        out MonsterDefinition monsterDefinition)
    {
        steelDefenderPower = BuildSteelDefenderPower(out monsterDefinition);

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetInnovationWeaponSteelDefender")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                //TODO: add short-rest camping activity to Inventor that would heal Blade by 1d8, Inventor level times per long rest, similar to Hit Die rolling by heroes 
                steelDefenderPower,
                BuildCommandSteelDefender(),
                BuildSteelDefenderShortRestRecovery(),
                BuildSteelDefenderAffinity())
            .AddToDB();
    }

    private static FeatureDefinitionPower BuildSteelDefenderShortRestRecovery()
    {
        const string NAME = "PowerInnovationWeaponSteelDefenderRecuperate";

        RestActivityDefinitionBuilder
            .Create("RestActivityInnovationWeaponSteelDefenderRecuperate")
            .SetGuiPresentation(NAME, Category.Feature)
            .SetRestData(
                RestDefinitions.RestStage.AfterRest,
                RestType.ShortRest,
                RestActivityDefinition.ActivityCondition.CanUsePower,
                PowerBundleContext.UseCustomRestPowerFunctorName,
                NAME)
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(
                ModifyPowerVisibility.Hidden,
                new ValidatorsValidatePowerUse(HasInjuredDefender),
                new ModifyRestPowerTitleHandler(GetRestPowerTitle),
                new TargetDefendingBlade())
            .SetUsesFixed(ActivationTime.Rest, RechargeRate.LongRest, 1, 0)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetHealingForm(HealingComputation.Dice, 0, DieType.D8, 1, false,
                                HealingCap.MaximumHitPoints)
                            .Build())
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(
            HasModifiedUses.Marker,
            new ModifyPowerPoolAmount
            {
                PowerPool = power,
                Type = PowerPoolBonusCalculationType.ClassLevel,
                Attribute = InventorClass.ClassName
            });

        return power;
    }

    private static RulesetCharacter GetBladeDefender(RulesetCharacter character)
    {
        var bladeEffect = character.powersUsedByMe.Find(p =>
            p.sourceDefinition.Name is SummonSteelDefenderPower or SummonAdvancedSteelDefenderPower);
        var summons = EffectHelpers.GetSummonedCreatures(bladeEffect);

        return summons.Count == 0 ? null : summons[0];
    }

    private static bool HasInjuredDefender(RulesetCharacter character)
    {
        return GetBladeDefender(character) is { IsMissingHitPoints: true };
    }

    private static string GetRestPowerTitle(RulesetCharacter character)
    {
        var blade = GetBladeDefender(character);

        if (blade == null)
        {
            return string.Empty;
        }

        return Gui.Format("Feature/&PowerInnovationWeaponSteelDefenderRecuperateFormat",
            blade.CurrentHitPoints.ToString(),
            blade.TryGetAttributeValue(AttributeDefinitions.HitPoints).ToString());
    }

    private static FeatureDefinitionPower BuildSteelDefenderPower(out MonsterDefinition monsterDefinition)
    {
        monsterDefinition = BuildSteelDefenderMonster();

        return FeatureDefinitionPowerBuilder
            .Create(SummonSteelDefenderPower)
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("SteelDefenderPower", Resources.SteelDefenderPower, 256, 128))
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Permanent)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 3, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetSummonCreatureForm(1, monsterDefinition.Name)
                            .Build())
                    .SetParticleEffectParameters(ConjureElementalAir)
                    .Build())
            .SetUniqueInstance()
            .AddCustomSubFeatures(
                RestrictEffectToNotTerminateWhileUnconscious.Marker,
                SkipEffectRemovalOnLocationChange.Always)
            .AddToDB();
    }

    private static FeatureDefinitionPower BuildAdvancedSteelDefenderPower(
        FeatureDefinitionPower overridenPower,
        MonsterDefinition steelDefenderMonster)
    {
        var defender = BuildAdvancedSteelDefenderMonster(steelDefenderMonster);

        return FeatureDefinitionPowerBuilder
            .Create(SummonAdvancedSteelDefenderPower)
            .SetGuiPresentation(SummonSteelDefenderPower, Category.Feature,
                Sprites.GetSprite("SteelDefenderPower", Resources.SteelDefenderPower, 256, 128))
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Permanent)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 3, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetSummonCreatureForm(1, defender.Name)
                            .Build())
                    .SetParticleEffectParameters(ConjureElementalAir)
                    .Build())
            .SetUniqueInstance()
            .SetOverriddenPower(overridenPower)
            .AddCustomSubFeatures(
                RestrictEffectToNotTerminateWhileUnconscious.Marker,
                SkipEffectRemovalOnLocationChange.Always,
                ValidatorsValidatePowerUse.NotInCombat)
            .AddToDB();
    }

    private static FeatureDefinitionSummoningAffinity BuildSteelDefenderAffinity()
    {
        var hpBonus = FeatureDefinitionAttributeModifierBuilder
            .Create("AttributeModifierInnovationWeaponSummonSteelDefenderHP")
            .SetGuiPresentationNoContent()
            .SetAddConditionAmount(AttributeDefinitions.HitPoints)
            .AddToDB();

        var toHit = FeatureDefinitionAttackModifierBuilder
            .Create("AttackModifierInnovationWeaponSummonSteelDefenderToHit")
            .SetGuiPresentationNoContent()
            .SetAttackRollModifier(1, AttackModifierMethod.SourceConditionAmount)
            .AddToDB();

        var toDamage = FeatureDefinitionAttackModifierBuilder
            .Create("AttackModifierInnovationWeaponSummonSteelDefenderDamage")
            .SetGuiPresentationNoContent()
            .SetDamageRollModifier(1, AttackModifierMethod.SourceConditionAmount)
            .AddToDB();

        var savingThrows = FeatureDefinitionSavingThrowAffinityBuilder
            .Create("SavingThrowAffinityInnovationWeaponSummonSteelDefender")
            .SetGuiPresentationNoContent()
            .AddCustomSubFeatures(
                new AddPBToSummonCheck(1,
                    AttributeDefinitions.Dexterity,
                    AttributeDefinitions.Constitution))
            .AddToDB();

        var skills = FeatureDefinitionAbilityCheckAffinityBuilder
            .Create("AbilityCheckAffinityInnovationWeaponSummonSteelDefenderSkills")
            .SetGuiPresentationNoContent()
            .AddCustomSubFeatures(
                new AddPBToSummonCheck(1, SkillDefinitions.Athletics),
                new AddPBToSummonCheck(2, SkillDefinitions.Perception))
            .AddToDB();

        return FeatureDefinitionSummoningAffinityBuilder
            .Create("SummoningAffinityInnovationWeaponSummonSteelDefender")
            .SetGuiPresentationNoContent()
            .SetRequiredMonsterTag(SteelDefenderTag)
            .SetAddedConditions(
                //Generic bonuses
                ConditionDefinitionBuilder
                    .Create("ConditionInnovationWeaponSummonSteelDefenderGeneric")
                    .SetGuiPresentationNoContent(true)
                    .SetSilent(Silent.WhenAddedOrRemoved)
                    .SetAmountOrigin(ConditionDefinition.OriginOfAmount.SourceSpellAttack)
                    .SetFeatures(savingThrows, skills)
                    .AddToDB(),
                //Bonuses from Inventor's spell attack
                ConditionDefinitionBuilder
                    .Create("ConditionInnovationWeaponSummonSteelDefenderSpellAttack")
                    .SetGuiPresentation(Category.Condition, Gui.EmptyContent)
                    .SetSilent(Silent.WhenAddedOrRemoved)
                    .SetPossessive()
                    .SetAmountOrigin(ConditionDefinition.OriginOfAmount.SourceSpellAttack)
                    .SetFeatures(toHit)
                    .AddToDB(),
                //Bonuses from Inventor's Proficiency Bonus
                ConditionDefinitionBuilder
                    .Create("ConditionInnovationWeaponSummonSteelDefenderProficiencyBonus")
                    .SetGuiPresentation(Category.Condition, Gui.EmptyContent)
                    .SetSilent(Silent.WhenAddedOrRemoved)
                    .SetAmountOrigin(ExtraOriginOfAmount.SourceProficiencyBonus)
                    .SetFeatures(toDamage)
                    .AddToDB(),
                //Bonuses from Inventor's level
                ConditionDefinitionBuilder
                    .Create("ConditionInnovationWeaponSummonSteelDefenderLevel")
                    .SetGuiPresentationNoContent(true)
                    .SetSilent(Silent.WhenAddedOrRemoved)
                    .SetAmountOrigin(ExtraOriginOfAmount.SourceClassLevel, InventorClass.ClassName)
                    .SetFeatures(hpBonus, hpBonus, hpBonus, hpBonus, hpBonus) // 5 HP per level
                    .AddToDB(),
                //Bonuses from Inventor's INT
                ConditionDefinitionBuilder
                    .Create("ConditionInnovationWeaponSummonSteelDefenderIntelligence")
                    .SetGuiPresentationNoContent(true)
                    .SetSilent(Silent.WhenAddedOrRemoved)
                    .SetAmountOrigin(ExtraOriginOfAmount.SourceAbilityBonus, AttributeDefinitions.Intelligence)
                    .SetFeatures(hpBonus) // 1 hp per INT mod
                    .AddToDB())
            .AddToDB();
    }

    private static MonsterDefinition BuildSteelDefenderMonster()
    {
        var monsterAttackSteelDefender = MonsterAttackDefinitionBuilder
            .Create("MonsterAttackSteelDefender")
            .SetGuiPresentation(Category.Item, GuiPresentationBuilder.EmptyString)
            .SetToHitBonus(0)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypeForce, 1, DieType.D8)
                            .SetCreatedBy(false, false)
                            .Build())
                    .Build())
            .AddToDB();

        var monster = MonsterDefinitionBuilder
            .Create("InnovationWeaponSteelDefender")
            .SetGuiPresentation(Category.Monster, MonsterDefinitions.Golem_Iron.GuiPresentation.SpriteReference)
            .SetDungeonMakerPresence(MonsterDefinition.DungeonMaker.None)
            .SetAbilityScores(14, 12, 14, 4, 10, 6)
            .SetSkillScores(
                (SkillDefinitions.Athletics, 2), //has feature that adds summoner's PB
                (SkillDefinitions.Perception, 0)) //has feature that adds summoner's PB x2
            .SetSavingThrowScores(
                (AttributeDefinitions.Dexterity, 1), //has feature that adds summoner's PB
                (AttributeDefinitions.Constitution, 2)) //has feature that adds summoner's PB
            .SetStandardHitPoints(2)
            .SetHitPointsBonus(2) //doesn't seem to be used anywhere
            .SetHitDice(DieType.D8, 1) //TODO: setup to 1 die per inventor level
            .SetArmorClass(15, EquipmentDefinitions.EmptyMonsterArmor) //natural armor
            .SetAttackIterations((1, monsterAttackSteelDefender))
            .SetFeatures(
                FeatureDefinitionMoveModes.MoveModeMove8,
                FeatureDefinitionSenses.SenseDarkvision,
                FeatureDefinitionDamageAffinitys.DamageAffinityPoisonImmunity,
                FeatureDefinitionPowerBuilder
                    .Create("PowerInnovationWeaponSteelDefenderRepair")
                    .SetGuiPresentation(Category.Feature,
                        Sprites.GetSprite("SteelDefenderRepair", Resources.SteelDefenderRepair, 256, 128))
                    .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest, 1, 3)
                    // RAW this can heal any other Inventor construct, this version only heals self
                    .SetEffectDescription(
                        EffectDescriptionBuilder
                            .Create()
                            .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                            .SetEffectForms(
                                EffectFormBuilder
                                    .Create()
                                    .SetHealingForm(HealingComputation.Dice, 4, DieType.D8, 2, false,
                                        HealingCap.MaximumHitPoints)
                                    .Build())
                            .Build())
                    .AddCustomSubFeatures(new ModifyEffectDescriptionRepair())
                    .AddToDB(),
                FeatureDefinitionConditionAffinityBuilder
                    .Create("ConditionAffinityInnovationWeaponSteelDefenderInitiative")
                    .SetGuiPresentationNoContent()
                    .SetConditionAffinityType(ConditionAffinityType.Immunity)
                    .SetConditionType(ConditionDefinitions.ConditionSurprised)
                    .AddCustomSubFeatures(ForceInitiativeToSummoner.Mark)
                    .AddToDB(),
                FeatureDefinitionPerceptionAffinityBuilder
                    .Create("PerceptionAffinitySteelDefender")
                    .SetGuiPresentationNoContent()
                    .CannotBeSurprised()
                    .AddToDB(),
                FeatureDefinitionActionAffinityBuilder
                    .Create("ActionAffinitySteelDefenderBasic")
                    .SetGuiPresentationNoContent()
                    .SetForbiddenActions(
                        Id.AttackMain, Id.AttackOff, Id.AttackFree, Id.AttackReadied, Id.AttackOpportunity, Id.Ready,
                        Id.PowerMain, Id.PowerBonus, Id.PowerNoCost, Id.PowerReaction, Id.SpendPower,
                        Id.Shove, Id.ShoveBonus, Id.ShoveFree)
                    .AddCustomSubFeatures(new SummonerHasConditionOrKOd())
                    .AddToDB(),
                FeatureDefinitionActionAffinitys.ActionAffinityFightingStyleProtection,
                FeatureDefinitionConditionAffinitys.ConditionAffinityCharmImmunity,
                FeatureDefinitionConditionAffinitys.ConditionAffinityExhaustionImmunity,
                FeatureDefinitionConditionAffinitys.ConditionAffinityPoisonImmunity,
                RulesContext.PowerTeleportSummon,
                RulesContext.PowerVanishSummon)
            .SetCreatureTags(SteelDefenderTag)
            .SetDefaultFaction(FactionDefinitions.Party)
            .SetFullyControlledWhenAllied(true)
            .SetHeight(6)
            .SetSizeDefinition(CharacterSizeDefinitions.Small)
            .SetCharacterFamily(InventorClass.InventorConstructFamily)
            .SetAlignment(MonsterDefinitionBuilder.NeutralAlignment)
            .NoExperienceGain()
            .SetChallengeRating(0)
            .SetBestiaryEntry(BestiaryDefinitions.BestiaryEntry.None)
            .SetDungeonMakerPresence(MonsterDefinition.DungeonMaker.None)
            .SetMonsterPresentation(
                MonsterPresentationBuilder
                    .Create()
                    .SetPrefab(MonsterDefinitions.Golem_Iron.MonsterPresentation.malePrefabReference)
                    .SetModelScale(0.25f)
                    .SetHasMonsterPortraitBackground(true)
                    .SetCanGeneratePortrait(true)
                    .Build())
            .AddToDB();

        return monster;
    }

    private static MonsterDefinition BuildAdvancedSteelDefenderMonster(MonsterDefinition steelDefenderMonster)
    {
        var monster = MonsterDefinitionBuilder
            .Create(steelDefenderMonster, "InnovationWeaponAdvancedSteelDefender")
            .SetArmorClass(17, EquipmentDefinitions.EmptyMonsterArmor) //natural armor
            .AddToDB();

        return monster;
    }

    private static FeatureDefinitionPower BuildCommandSteelDefender()
    {
        var condition = ConditionDefinitionBuilder
            .Create(CommandSteelDefenderCondition)
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create("PowerInventorWeaponSteelDefenderCommand")
            .SetGuiPresentation(Category.Feature, Command)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(condition, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(new ShowInCombatWhenHasBlade(), new ApplyBeforeTurnEnd(condition, power));

        return power;
    }

    private static FeatureDefinitionPower BuildArcaneJolt()
    {
        //TODO: make Steel defender able to trigger this power
        //TODO: bonus points if we manage to add healing part of this ability
        return FeatureDefinitionPowerBuilder
            .Create("PowerInnovationWeaponArcaneJolt")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("InventorArcaneJolt", Resources.InventorArcaneJolt, 256, 128))
            .SetUsesAbilityBonus(ActivationTime.OnAttackHit, RechargeRate.LongRest, AttributeDefinitions.Intelligence)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 1, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypeForce, 2, DieType.D6)
                            .SetDiceAdvancement(LevelSourceType.CharacterLevel, 0, 2, 6, 9)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(
                CountPowerUseInSpecialFeatures.Marker,
                new ValidatorsValidatePowerUse(c => !JoltUsedThisTurn(c)),
                ModifyPowerVisibility.Default)
            .SetShowCasting(false)
            .AddToDB();
    }

    // 2024 Repair: 2d8 + Intelligence modifier, on the defender or another Construct within 5 feet
    private sealed class ModifyEffectDescriptionRepair : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return SubclassEditionContext.Uses2024 && definition.Name == "PowerInnovationWeaponSteelDefenderRepair";
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            effectDescription.rangeType = RangeType.Distance;
            effectDescription.rangeParameter = 1;
            effectDescription.targetType = TargetType.IndividualsUnique;
            effectDescription.targetParameter = 1;
            effectDescription.restrictedCreatureFamilies = [InventorClass.InventorConstructFamily];

            var summoner = character.GetMySummoner()?.RulesetCharacter;

            if (summoner == null)
            {
                return effectDescription;
            }

            var intelligence = summoner.TryGetAttributeValue(AttributeDefinitions.Intelligence);
            var bonus = AttributeDefinitions.ComputeAbilityScoreModifier(intelligence);

            foreach (var form in effectDescription.EffectForms.Where(x =>
                         x.FormType == EffectForm.EffectFormType.Healing))
            {
                form.HealingForm.BonusHealing = bonus;
            }

            return effectDescription;
        }
    }

    private static readonly string[] JoltNames =
    [
        "PowerInnovationWeaponArcaneJolt", "PowerInnovationWeaponArcaneJoltRestorative"
    ];

    // Arcane Jolt can be used no more than once per turn, whoever triggers it (Artificer or Steel Defender)
    private static bool JoltUsedThisTurn(RulesetCharacter character)
    {
        var user = GameLocationCharacter.GetFromActor(character);

        return user == null ||
               JoltNames.Any(x => user.UsedSpecialFeatures.TryGetValue(x, out var uses) && uses > 0);
    }

    private static FeatureDefinitionPower BuildRestorativeEnergy(FeatureDefinitionPower arcaneJolt)
    {
        return FeatureDefinitionPowerSharedPoolBuilder
            .Create("PowerInnovationWeaponArcaneJoltRestorative")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("InventorArcaneJolt", Resources.InventorArcaneJolt, 256, 128))
            .SetSharedPool(ActivationTime.OnAttackHit, arcaneJolt)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    // RAW the recipient is within 30 feet of the target; here it is within 30 feet of the user
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetHealingForm(HealingComputation.Dice, 0, DieType.D6, 2, false,
                                HealingCap.MaximumHitPoints)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(
                CountPowerUseInSpecialFeatures.Marker,
                new ValidatorsValidatePowerUse(c => !JoltUsedThisTurn(c)),
                new ModifyEffectDescriptionJoltHealing(),
                ModifyPowerVisibility.Default)
            .SetShowCasting(false)
            .AddToDB();
    }

    // powers granted to the Steel Defender: they spend the Artificer's Arcane Jolt uses
    private static FeatureDefinitionPower BuildDefenderJolt(FeatureDefinitionPower arcaneJolt, bool restorative)
    {
        var name = restorative ? "PowerInnovationWeaponArcaneJoltRestorative" : "PowerInnovationWeaponArcaneJolt";

        return FeatureDefinitionPowerBuilder
            .Create($"{name}SteelDefender")
            .SetGuiPresentation(name, Category.Feature,
                Sprites.GetSprite("InventorArcaneJolt", Resources.InventorArcaneJolt, 256, 128))
            .SetUsesFixed(ActivationTime.OnAttackHit)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(
                        restorative ? Side.Ally : Side.Enemy,
                        RangeType.Distance,
                        restorative ? 6 : 1,
                        TargetType.IndividualsUnique)
                    .SetEffectForms(
                        restorative
                            ? EffectFormBuilder
                                .Create()
                                .SetHealingForm(HealingComputation.Dice, 0, DieType.D6, 2, false,
                                    HealingCap.MaximumHitPoints)
                                .Build()
                            : EffectFormBuilder
                                .Create()
                                .SetDamageForm(DamageTypeForce, 2, DieType.D6)
                                .Build())
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(c =>
                {
                    var summoner = c.GetMySummoner()?.RulesetCharacter;

                    return summoner != null &&
                           summoner.GetSubclassLevel(InventorClass.Class, "InnovationWeapon") >= 9 &&
                           !JoltUsedThisTurn(summoner) &&
                           summoner.GetRemainingUsesOfPower(PowerProvider.Get(arcaneJolt, summoner)) > 0;
                }),
                new ModifyEffectDescriptionJoltDefender(restorative),
                new PowerOrSpellFinishedByMeJoltDefender(arcaneJolt, name),
                ModifyPowerVisibility.Default)
            .SetShowCasting(false)
            .AddToDB();
    }

    private static int SummonerLevel(RulesetCharacter character)
    {
        var summoner = character.GetMySummoner()?.RulesetCharacter ?? character;

        return summoner.GetClassLevel(InventorClass.Class);
    }

    // Improved Jolt: 4d6 at level 15
    private sealed class ModifyEffectDescriptionJoltHealing : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == "PowerInnovationWeaponArcaneJoltRestorative";
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            foreach (var form in effectDescription.EffectForms.Where(x =>
                         x.FormType == EffectForm.EffectFormType.Healing))
            {
                form.HealingForm.DiceNumber = SummonerLevel(character) >= 15 ? 4 : 2;
            }

            return effectDescription;
        }
    }

    private sealed class ModifyEffectDescriptionJoltDefender(bool restorative) : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name ==
                   (restorative
                       ? "PowerInnovationWeaponArcaneJoltRestorativeSteelDefender"
                       : "PowerInnovationWeaponArcaneJoltSteelDefender");
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var dice = SummonerLevel(character) >= 15 ? 4 : 2;

            foreach (var form in effectDescription.EffectForms)
            {
                switch (form.FormType)
                {
                    case EffectForm.EffectFormType.Healing:
                        form.HealingForm.DiceNumber = dice;
                        break;
                    case EffectForm.EffectFormType.Damage:
                        form.DamageForm.DiceNumber = dice;
                        break;
                }
            }

            return effectDescription;
        }
    }

    private sealed class PowerOrSpellFinishedByMeJoltDefender(FeatureDefinitionPower arcaneJolt, string name)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var summoner = action.ActingCharacter.RulesetCharacter.GetMySummoner();

            if (summoner == null)
            {
                yield break;
            }

            var rulesetSummoner = summoner.RulesetCharacter;

            rulesetSummoner.UsePower(PowerProvider.Get(arcaneJolt, rulesetSummoner));
            summoner.UsedSpecialFeatures.TryGetValue(name, out var uses);
            summoner.UsedSpecialFeatures[name] = uses + 1;
        }
    }

    //
    // Extra Attack: you can forgo one of your attacks when you take the Attack action to command your Steel Defender
    // to take the Force-Empowered Rend action
    //

    private static FeatureDefinitionPower BuildForgoAttackCommand()
    {
        var condition = ConditionDefinitionBuilder
            .Create("ConditionInnovationWeaponForgoAttackCommand")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        return FeatureDefinitionPowerBuilder
            .Create("PowerInnovationWeaponForgoAttackCommand")
            .SetGuiPresentation(Category.Feature, Command)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(
                                DatabaseRepository.GetDatabase<ConditionDefinition>()
                                    .GetElement(CommandSteelDefenderCondition),
                                ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddCustomSubFeatures(
                ClassHolder.Inventor,
                new ValidatorsValidatePowerUse(c =>
                {
                    var user = GameLocationCharacter.GetFromActor(c);

                    return Gui.Battle != null &&
                           user != null &&
                           user.UsedMainAttacks > 0 &&
                           user.UsedMainAttacks < user.GetAllowedMainAttacksForRank(
                               user.currentActionRankByType[ActionType.Main] - 1) &&
                           !c.HasConditionOfType(condition.Name);
                }),
                new PowerOrSpellFinishedByMeForgoAttack(condition))
            .AddToDB();
    }

    private sealed class PowerOrSpellFinishedByMeForgoAttack(ConditionDefinition marker) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var character = action.ActingCharacter;

            // the forgone attack counts as made
            character.UsedMainAttacks++;

            var rank = character.currentActionRankByType[ActionType.Main] - 1;
            var maxAttacks = character.GetAllowedMainAttacksForRank(rank);

            if (character.UsedMainAttacks < maxAttacks)
            {
                character.currentActionRankByType[ActionType.Main]--;
            }
            else
            {
                character.UsedMainAttacks = 0;
            }

            character.RulesetCharacter.InflictCondition(
                marker.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                character.RulesetCharacter.guid,
                character.RulesetCharacter.CurrentFaction.Name,
                1,
                marker.Name,
                0,
                0,
                0);

            yield break;
        }
    }

    private static FeatureDefinitionFeatureSet BuildImprovedDefenderFeatureSet(
        FeatureDefinitionPower steelDefenderPower, MonsterDefinition steelDefenderMonster)
    {
        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetInnovationWeaponImprovedDefender")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(BuildAdvancedSteelDefenderPower(steelDefenderPower, steelDefenderMonster))
            .AddToDB();
    }

    private class SummonerHasConditionOrKOd : IValidateDefinitionApplication, ICharacterTurnStartListener
    {
        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            // if commanded allow anything
            if (IsCommanded(locationCharacter.RulesetCharacter))
            {
                return;
            }

            // if not commanded it cannot move
            locationCharacter.usedTacticalMoves = locationCharacter.MaxTacticalMoves;

            // or use powers so force the dodge action
            locationCharacter.MyExecuteActionDodge();
        }

        public bool IsValid(BaseDefinition definition, RulesetCharacter character)
        {
            //Apply limits if not commanded
            return !IsCommanded(character);
        }

        private static bool IsCommanded(RulesetCharacter character)
        {
            //can act freely outside of battle
            if (Gui.Battle == null)
            {
                return true;
            }

            var summoner = character.GetMySummoner()?.RulesetCharacter;

            //shouldn't happen, but consider being commanded in this case
            if (summoner == null)
            {
                return true;
            }

            //can act if summoner is KO
            return summoner.IsUnconscious ||
                   //can act if summoner commanded
                   summoner.HasConditionOfType(CommandSteelDefenderCondition);
        }
    }

    private class ApplyBeforeTurnEnd(ConditionDefinition condition, FeatureDefinitionPower power)
        : ICharacterBeforeTurnEndListener
    {
        public void OnCharacterBeforeTurnEnded(GameLocationCharacter locationCharacter)
        {
            var status = locationCharacter.GetActionStatus(Id.PowerBonus, ActionScope.Battle);

            if (status != ActionStatus.Available)
            {
                return;
            }

            var rulesetCharacter = locationCharacter.RulesetCharacter;

            rulesetCharacter.LogCharacterUsedPower(power);
            rulesetCharacter.InflictCondition(
                condition.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.StartOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                condition.Name,
                0,
                0,
                0);
        }
    }

    private class ShowInCombatWhenHasBlade : IValidatePowerUse
    {
        public bool CanUsePower(RulesetCharacter character, FeatureDefinitionPower featureDefinitionPower)
        {
            return Gui.Battle != null && GetBladeDefender(character) != null;
        }
    }

    private class TargetDefendingBlade : IRetargetCustomRestPower
    {
        public GameLocationCharacter GetTarget(RulesetCharacter character)
        {
            return GameLocationCharacter.GetFromActor(GetBladeDefender(character));
        }
    }
}
