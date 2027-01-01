using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static FeatureDefinitionAttributeModifier;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Models.ItemPropertyDescriptionsContext;
using Color = UnityEngine.Color;

namespace SolastaUnfinishedBusiness.Models;

// Wand of Paralysis, Wand of Teeth, Bellows of Strangulation, Scimitar of Speed, Boots of Speed,
// Ring of Free Action, Staff of Striking, Staff of Withering, Dazzling Weapon, Mace of Disruption,
// Javelin of Lightning, Tramontane Armor, Repulsion Shield and Thunderous Greatclub
internal static class CombatMagicItemsContext
{
    private const string WandOfParalysisName = "WandOfParalysis";
    private const string WandOfTeethName = "WandOfTeeth";
    private const string BellowsName = "BellowsOfStrangulation";
    private const string ScimitarOfSpeedName = "ScimitarOfSpeed";
    private const string BootsOfSpeedName = "BootsOfSpeed";
    private const string RingOfFreeActionName = "RingOfFreeAction";
    private const string StaffOfStrikingName = "StaffOfStriking";
    private const string StaffOfWitheringName = "StaffOfWithering";
    private const string DazzlingWeaponName = "DazzlingWeapon";
    private const string MaceOfDisruptionName = "MaceOfDisruption";
    private const string JavelinOfLightningName = "JavelinOfLightning";
    private const string TramontaneArmorName = "TramontaneArmor";
    private const string RepulsionShieldName = "RepulsionShield";
    private const string ThunderousGreatclubName = "ThunderousGreatclub";

    private const int ConeRange30 = 6; // 30 ft
    private const int Range60 = 12; // 60 ft

    private static readonly (string name, ItemDefinition definition)[] DazzlingWeaponTypes =
    [
        ("Dagger", ItemDefinitions.Dagger),
        ("Shortsword", ItemDefinitions.Shortsword),
        ("Rapier", ItemDefinitions.Rapier),
        ("Longsword", ItemDefinitions.Longsword),
        ("Greatsword", ItemDefinitions.Greatsword),
        ("Mace", ItemDefinitions.Mace),
        ("Battleaxe", ItemDefinitions.Battleaxe),
        ("Warhammer", ItemDefinitions.Warhammer)
    ];

    private static readonly (string name, ItemDefinition definition)[] TramontaneArmorTypes =
    [
        ("Leather", ItemDefinitions.Leather),
        ("StuddedLeather", ItemDefinitions.StuddedLeather),
        ("HideArmor", ItemDefinitions.HideArmor),
        ("ChainShirt", ItemDefinitions.ChainShirt),
        ("ScaleMail", ItemDefinitions.ScaleMail),
        ("Breastplate", ItemDefinitions.Breastplate),
        ("HalfPlate", ItemDefinitions.HalfPlate)
    ];

    internal static readonly List<ItemDefinition> AllItems = [];

    internal static void Load()
    {
        BuildWandOfParalysis();
        BuildWandOfTeeth();
        BuildBellowsOfStrangulation();
        BuildScimitarOfSpeed();
        BuildBootsOfSpeed();
        BuildRingOfFreeAction();
        BuildStaffOfStriking();
        BuildStaffOfWithering();
        BuildDazzlingWeapons();
        BuildMaceOfDisruption();
        BuildJavelinOfLightning();
        BuildTramontaneArmors();
        BuildRepulsionShield();
        BuildThunderousGreatclub();

        foreach (var item in AllItems)
        {
            item.inDungeonEditor = Main.Settings.AddNewWeaponsAndRecipesToEditor;
        }
    }

    private static void Register(ItemDefinition item, ShopItemType shopItemType)
    {
        AllItems.Add(item);
        MerchantContext.AddItem(item, shopItemType);
    }

    #region Helpers

    internal static DeviceFunctionDescription ChargePowerFunction(FeatureDefinitionPower power, int charges)
    {
        return new DeviceFunctionDescriptionBuilder()
            .SetUsage(
                EquipmentDefinitions.ItemUsage.Charges,
                DeviceFunctionDescription.FunctionUseAffinity.ChargeCost,
                charges)
            .SetPower(power)
            .Build();
    }

    internal static DeviceFunctionDescription ChargeSpellFunction(SpellDefinition spell, int charges)
    {
        return new DeviceFunctionDescriptionBuilder()
            .SetUsage(
                EquipmentDefinitions.ItemUsage.Charges,
                DeviceFunctionDescription.FunctionUseAffinity.ChargeCost,
                charges)
            .SetSpell(spell)
            .Build();
    }

    // a hidden power used by a device to show and recharge its charges
    internal static FeatureDefinitionPower BuildChargesPower(string name)
    {
        return FeatureDefinitionPowerBuilder
            .Create($"Power{name}Charges")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();
    }

    internal static bool IsWielding(RulesetCharacter character, string itemNamePrefix)
    {
        return character.GetOriginalHero() is { } hero &&
               new[] { EquipmentDefinitions.SlotTypeMainHand, EquipmentDefinitions.SlotTypeOffHand }
                   .Select(slot => hero.CharacterInventory.InventorySlotsByName[slot].EquipedItem)
                   .Any(item => item != null && item.ItemDefinition.Name.StartsWith(itemNamePrefix));
    }

    internal static RulesetItemDevice GetHeldDevice(RulesetCharacter character, string itemName)
    {
        return character.GetOriginalHero()?.CharacterInventory.InventorySlotsByName.Values
            .Where(x => x.SlotTypeDefinition != SlotTypeDefinitions.ContainerSlot)
            .Select(x => x.EquipedItem)
            .OfType<RulesetItemDevice>()
            .FirstOrDefault(x => x.ItemDefinition.Name == itemName);
    }

    internal static bool IsAttackWithItem(RulesetAttackMode attackMode, string itemName)
    {
        return attackMode is { thrown: false } &&
               attackMode.SourceDefinition is ItemDefinition { Name: var name } &&
               name == itemName;
    }

    // creatures the target is hit by melee attacks: the attack mode must be a melee weapon attack mode
    private static bool IsMeleeHit(RulesetAttackMode attackMode, RollOutcome rollOutcome)
    {
        return rollOutcome is RollOutcome.Success or RollOutcome.CriticalSuccess &&
               attackMode != null &&
               ValidatorsWeapon.IsMelee(attackMode);
    }

    #endregion

    #region Wand of Paralysis

    private static void BuildWandOfParalysis()
    {
        const int DC = 15;

        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{WandOfParalysisName}")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.HoldPerson)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, Range60, TargetType.IndividualsUnique)
                    .ExcludeCaster()
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Constitution,
                        false,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Constitution,
                        DC)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(ConditionDefinitions.ConditionParalyzed,
                                ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.HoldPerson)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.WandMagicMissile, WandOfParalysisName)
            .SetGuiPresentation(Category.Item,
                Sprites.GetSprite(WandOfParalysisName, Resources.WandOfParalysis, 128))
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement(MagicItemsContext.SpellcasterClasses)
            .SetGold(4000)
            .SetUsableDeviceDescription(
                new UsableDeviceDescriptionBuilder()
                    .SetUsage(EquipmentDefinitions.ItemUsage.Charges)
                    .SetChargesCapitalNumber(7)
                    // regains 1d6 + 1 expended charges daily at dawn
                    .SetRecharge(RechargeRate.Dawn, 1, DieType.D6, 1)
                    // if the last charge is expended, roll a d20: on a 1 the wand is destroyed
                    .SetOutOfChargesConsequence(EquipmentDefinitions.ItemOutOfCharges.DestroyOnRoll1)
                    .SetSaveDc(DC)
                    .AddFunctions(ChargePowerFunction(power, 1))
                    .Build())
            .AddToDB();

        Register(item, ShopItemType.MagicItemRare);
    }

    #endregion

    #region Wand of Teeth

    private static void BuildWandOfTeeth()
    {
        const int DC = 15;

        var conditionPoisoned = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionPoisoned, $"Condition{WandOfTeethName}Poisoned")
            .SetParentCondition(ConditionDefinitions.ConditionPoisoned)
            .SetSpecialDuration(DurationType.Round, 0, TurnOccurenceType.StartOfTurn)
            .AddToDB();

        var functions = new List<DeviceFunctionDescription>();

        for (var charges = 1; charges <= 3; charges++)
        {
            var power = FeatureDefinitionPowerBuilder
                .Create($"Power{WandOfTeethName}{charges}")
                .SetGuiPresentation(Category.Feature, SpellDefinitions.ConeOfCold)
                .SetUsesFixed(ActivationTime.Action)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Cone, ConeRange30)
                        .ExcludeCaster()
                        .SetSavingThrowData(
                            false,
                            AttributeDefinitions.Dexterity,
                            false,
                            EffectDifficultyClassComputation.FixedValue,
                            AttributeDefinitions.Dexterity,
                            DC)
                        .SetEffectForms(
                            EffectFormBuilder
                                .Create()
                                .SetDamageForm(DamageTypePiercing, charges, DieType.D8)
                                .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                                .Build(),
                            EffectFormBuilder
                                .Create()
                                .SetConditionForm(conditionPoisoned, ConditionForm.ConditionOperation.Add)
                                .HasSavingThrow(EffectSavingThrowType.Negates)
                                .Build())
                        .SetParticleEffectParameters(SpellDefinitions.ConeOfCold)
                        .Build())
                .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
                .AddToDB();

            functions.Add(ChargePowerFunction(power, charges));
        }

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.WandMagicMissile, WandOfTeethName)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(WandOfTeethName, Resources.WandOfTeeth, 128))
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .NoAttunement()
            .SetGold(4000)
            .SetUsableDeviceDescription(
                new UsableDeviceDescriptionBuilder()
                    .SetUsage(EquipmentDefinitions.ItemUsage.Charges)
                    .SetChargesCapitalNumber(10)
                    // regains 1d10 expended charges daily at dawn
                    .SetRecharge(RechargeRate.Dawn, 1, DieType.D10)
                    .SetOutOfChargesConsequence(EquipmentDefinitions.ItemOutOfCharges.DestroyOnRoll1)
                    .SetSaveDc(DC)
                    .AddFunctions([.. functions])
                    .Build())
            .AddToDB();

        Register(item, ShopItemType.MagicItemRare);
    }

    #endregion

    #region Bellows of Strangulation

    private static void BuildBellowsOfStrangulation()
    {
        const int DC = 15;

        // one condition per command word so that each tooltip shows its own range / area, save and duration
        ConditionDefinition BuildCondition(string name)
        {
            return ConditionDefinitionBuilder
                .Create(ConditionDefinitions.ConditionIncapacitated, name)
                .SetParentCondition(ConditionDefinitions.ConditionIncapacitated)
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionIncapacitated)
                .AddToDB();
        }

        var conditionSingle = BuildCondition($"Condition{BellowsName}Incapacitated");
        var conditionCone = BuildCondition($"Condition{BellowsName}ConeIncapacitated");

        FeatureDefinitionPower BuildPower(
            string suffix, TargetType targetType, RangeType rangeType, int range, ConditionDefinition condition)
        {
            return FeatureDefinitionPowerBuilder
                .Create($"Power{BellowsName}{suffix}")
                .SetGuiPresentation(Category.Feature, SpellDefinitions.Slow)
                .SetUsesFixed(ActivationTime.Action)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Minute, 1)
                        .SetTargetingData(Side.All, rangeType, range, targetType,
                            targetType == TargetType.Cone ? ConeRange30 : 1)
                        .ExcludeCaster()
                        .SetSavingThrowData(
                            false,
                            AttributeDefinitions.Constitution,
                            false,
                            EffectDifficultyClassComputation.FixedValue,
                            AttributeDefinitions.Constitution,
                            DC)
                        .SetEffectForms(
                            EffectFormBuilder
                                .Create()
                                .SetConditionForm(condition, ConditionForm.ConditionOperation.Add)
                                .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                                .Build())
                        .SetParticleEffectParameters(SpellDefinitions.Slow)
                        .Build())
                .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
                .AddToDB();
        }

        var powerSingle = BuildPower("Single", TargetType.IndividualsUnique, RangeType.Distance, Range60, conditionSingle);
        var powerCone = BuildPower("Cone", TargetType.Cone, RangeType.Self, 0, conditionCone);

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.WandMagicMissile, BellowsName)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(BellowsName, Resources.BellowsOfStrangulation, 128))
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .NoAttunement()
            .SetGold(4000)
            .SetUsableDeviceDescription(
                new UsableDeviceDescriptionBuilder()
                    .SetUsage(EquipmentDefinitions.ItemUsage.Charges)
                    .SetChargesCapitalNumber(6)
                    // regains 1d6 + 1 expended charges daily at dawn
                    .SetRecharge(RechargeRate.Dawn, 1, DieType.D6, 1)
                    .SetOutOfChargesConsequence(EquipmentDefinitions.ItemOutOfCharges.DestroyOnRoll1)
                    // the save DC of Cloudkill; the other two command words use a fixed DC 15
                    .SetSaveDc(17)
                    .AddFunctions(
                        ChargePowerFunction(powerSingle, 1),
                        ChargePowerFunction(powerCone, 3),
                        ChargeSpellFunction(SpellDefinitions.CloudKill, 5))
                    .Build())
            .AddToDB();

        Register(item, ShopItemType.MagicItemRare);
    }

    #endregion

    #region Scimitar of Speed

    private static void BuildScimitarOfSpeed()
    {
        // RAW one attack as a Bonus Action each turn; here a bonus action power that makes one attack with the scimitar
        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{ScimitarOfSpeedName}")
            .SetGuiPresentation(Category.Feature, hidden: false)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(
                character => IsWielding(character, ScimitarOfSpeedName) &&
                             ValidatorsCharacter.HasBonusAttackAvailable(character)),
            new PowerOrSpellFinishedByMeScimitarOfSpeed());

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.Scimitar, ScimitarOfSpeedName)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(ScimitarOfSpeedName, Resources.ScimitarOfSpeed, 128))
            .SetItemRarity(ItemRarity.VeryRare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetGold(15000)
            .SetStaticProperties(WeaponPlus2, BuildFrom(power, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemVeryRare);
    }

    private sealed class PowerOrSpellFinishedByMeScimitarOfSpeed : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var attacker = action.ActingCharacter;
            var target = action.ActionParams.TargetCharacters
                .FirstOrDefault(x => x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false });

            if (target == null)
            {
                yield break;
            }

            var attackMode = attacker.FindActionAttackMode(ActionDefinitions.Id.AttackMain)?.Clone();

            if (attackMode == null || !IsAttackWithItem(attackMode, ScimitarOfSpeedName))
            {
                yield break;
            }

            attacker.MyExecuteActionAttack(
                ActionDefinitions.Id.AttackFree,
                target,
                attackMode,
                new ActionModifier());
        }
    }

    #endregion

    #region Boots of Speed

    private static void BuildBootsOfSpeed()
    {
        var movementAffinity = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinity{BootsOfSpeedName}")
            .SetGuiPresentation(Category.Feature)
            .SetBaseSpeedMultiplicativeModifier(2)
            .AddToDB();

        var featureOpportunity = FeatureDefinitionBuilder
            .Create($"Feature{BootsOfSpeedName}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureOpportunity.AddCustomSubFeatures(new PhysicalAttackInitiatedOnMeBootsOfSpeed(featureOpportunity));

        var conditionSpeed = ConditionDefinitionBuilder
            .Create($"Condition{BootsOfSpeedName}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHasted)
            .SetPossessive()
            .SetFeatures(movementAffinity, featureOpportunity)
            .AddToDB();

        // RAW 10 minutes in total until the next Long Rest; here one activation of up to 10 minutes per Long Rest
        var powerOn = FeatureDefinitionPowerBuilder
            .Create($"Power{BootsOfSpeedName}")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Haste)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionSpeed))
                    .SetParticleEffectParameters(SpellDefinitions.Haste)
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(ValidatorsCharacter.HasNoneOfConditions(conditionSpeed.Name)))
            .AddToDB();

        var powerOff = FeatureDefinitionPowerBuilder
            .Create($"Power{BootsOfSpeedName}Off")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Haste)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(conditionSpeed, ConditionForm.ConditionOperation.Remove))
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(ValidatorsCharacter.HasAnyOfConditions(conditionSpeed.Name)))
            .AddToDB();

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.BootsOfElvenKind, BootsOfSpeedName)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(BootsOfSpeedName, Resources.BootsOfSpeed, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetGold(4000)
            .SetStaticProperties(BuildFrom(powerOn, false), BuildFrom(powerOff, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemRare);
    }

    private sealed class PhysicalAttackInitiatedOnMeBootsOfSpeed(FeatureDefinition feature)
        : IPhysicalAttackInitiatedOnMe
    {
        public IEnumerator OnPhysicalAttackInitiatedOnMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier attackModifier,
            RulesetAttackMode attackMode)
        {
            if (action.ActionId == ActionDefinitions.Id.AttackOpportunity)
            {
                attackModifier.AttackAdvantageTrends.Add(
                    new TrendInfo(-1, FeatureSourceType.CharacterFeature, feature.Name, feature));
            }

            yield break;
        }
    }

    #endregion

    #region Ring of Free Action

    private static void BuildRingOfFreeAction()
    {
        // RAW magic can't give you Paralyzed or Restrained; here no source can, as with the Freedom of Movement spell
        var movementAffinity = FeatureDefinitionMovementAffinityBuilder
            .Create(FeatureDefinitionMovementAffinitys.MovementAffinityFreedomOfMovement,
                $"MovementAffinity{RingOfFreeActionName}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var conditionAffinityParalyzed = FeatureDefinitionConditionAffinityBuilder
            .Create(GetDefinition<FeatureDefinitionConditionAffinity>("ConditionAffinityFreedomOfMovementParalyzed"),
                $"ConditionAffinity{RingOfFreeActionName}Paralyzed")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var conditionAffinityRestrained = FeatureDefinitionConditionAffinityBuilder
            .Create(GetDefinition<FeatureDefinitionConditionAffinity>("ConditionAffinityFreedomOfMovementRestrained"),
                $"ConditionAffinity{RingOfFreeActionName}Restrained")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var item = ItemDefinitionBuilder
            .Create(GetDefinition<ItemDefinition>("RingOfColdResistance"), RingOfFreeActionName)
            .SetGuiPresentation(Category.Item,
                Sprites.GetSprite(RingOfFreeActionName, Resources.RingOfFreeAction, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetGold(4000)
            .SetStaticProperties(
                BuildFrom(movementAffinity, false),
                BuildFrom(conditionAffinityParalyzed, false),
                BuildFrom(conditionAffinityRestrained, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemRare);
    }

    #endregion

    #region Staff of Striking

    private static void BuildStaffOfStriking()
    {
        var powerCharges = BuildChargesPower(StaffOfStrikingName);

        var featureOnHit = FeatureDefinitionBuilder
            .Create($"Feature{StaffOfStrikingName}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureOnHit.AddCustomSubFeatures(new CustomBehaviorStaffOfStriking(featureOnHit));

        var item = MagicItemsContext.BuildStaff(StaffOfStrikingName, ItemRarity.VeryRare, 40000,
            new UsableDeviceDescriptionBuilder()
                .SetUsage(EquipmentDefinitions.ItemUsage.Charges)
                .SetChargesCapitalNumber(10)
                // regains 1d6 + 4 expended charges daily at dawn
                .SetRecharge(RechargeRate.Dawn, 1, DieType.D6, 4)
                .SetOutOfChargesConsequence(EquipmentDefinitions.ItemOutOfCharges.Persist)
                .AddFunctions(ChargePowerFunction(powerCharges, 1))
                .Build(),
            new MagicItemsContext.DeviceSpellLevels(),
            Resources.StaffOfStriking,
            [],
            WeaponPlus3,
            BuildFrom(featureOnHit, false),
            BuildFrom(powerCharges, false));

        Register(item, ShopItemType.MagicItemVeryRare);
    }

    // when you hit with a melee attack you can expend up to 3 charges, each dealing an extra 1d6 Force damage
    private sealed class CustomBehaviorStaffOfStriking(FeatureDefinition feature)
        : IPhysicalAttackBeforeHitConfirmedOnEnemy
    {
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
            if (rangedAttack ||
                !IsAttackWithItem(attackMode, StaffOfStrikingName) ||
                !ValidatorsWeapon.IsMelee(attackMode))
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;
            var staff = GetHeldDevice(rulesetAttacker, StaffOfStrikingName);

            if (staff == null || staff.RemainingCharges <= 0)
            {
                yield break;
            }

            var charges = staff.RemainingCharges;
            var selected = -1;

            yield return attacker.MyReactToSelectOption(
                attacker,
                StaffOfStrikingName,
                $"CustomReaction{StaffOfStrikingName}Description".Formatted(Category.Reaction, defender.Name),
                [
                    (Gui.Localize($"Reaction/&CustomReaction{StaffOfStrikingName}One"), charges >= 1),
                    (Gui.Localize($"Reaction/&CustomReaction{StaffOfStrikingName}Two"), charges >= 2),
                    (Gui.Localize($"Reaction/&CustomReaction{StaffOfStrikingName}Three"), charges >= 3)
                ],
                option => selected = option,
                0,
                battleManager);

            if (selected < 0)
            {
                yield break;
            }

            var spent = selected + 1;

            staff.SpendCharges(spent);
            rulesetAttacker.LogCharacterUsedFeature(feature);

            // part of the hit, so a critical hit doubles these dice too
            actualEffectForms.Add(EffectFormBuilder.DamageForm(DamageTypeForce, spent, DieType.D6));
        }
    }

    #endregion

    #region Staff of Withering

    private static void BuildStaffOfWithering()
    {
        const int DC = 15;

        var powerCharges = BuildChargesPower(StaffOfWitheringName);

        var savingThrowAffinity = FeatureDefinitionSavingThrowAffinityBuilder
            .Create($"SavingThrowAffinity{StaffOfWitheringName}")
            .SetGuiPresentation($"Condition{StaffOfWitheringName}Withered", Category.Condition)
            .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false,
                AttributeDefinitions.Strength, AttributeDefinitions.Constitution)
            .AddToDB();

        var abilityCheckAffinity = FeatureDefinitionAbilityCheckAffinityBuilder
            .Create($"AbilityCheckAffinity{StaffOfWitheringName}")
            .SetGuiPresentation($"Condition{StaffOfWitheringName}Withered", Category.Condition)
            .BuildAndSetAffinityGroups(
                CharacterAbilityCheckAffinity.Disadvantage,
                DieType.D1,
                0,
                AbilityCheckGroupOperation.AddDie,
                (AttributeDefinitions.Strength, ""),
                (AttributeDefinitions.Constitution, ""))
            .AddToDB();

        var conditionWithered = ConditionDefinitionBuilder
            .Create($"Condition{StaffOfWitheringName}Withered")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBleeding)
            .SetConditionType(ConditionType.Detrimental)
            .SetSilent(Silent.None)
            .SetFeatures(savingThrowAffinity, abilityCheckAffinity)
            .AddToDB();

        conditionWithered.durationType = DurationType.Hour;
        conditionWithered.durationParameter = 1;

        var powerWithered = FeatureDefinitionPowerBuilder
            .Create($"Power{StaffOfWitheringName}Effect")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 1, TargetType.IndividualsUnique)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Constitution,
                        false,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Constitution,
                        DC)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionWithered, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetImpactEffectParameters(SpellDefinitions.RayOfEnfeeblement)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var featureOnHit = FeatureDefinitionBuilder
            .Create($"Feature{StaffOfWitheringName}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureOnHit.AddCustomSubFeatures(new CustomBehaviorStaffOfWithering(featureOnHit, powerWithered));

        var item = MagicItemsContext.BuildStaff(StaffOfWitheringName, ItemRarity.Rare, 4000,
            new UsableDeviceDescriptionBuilder()
                .SetUsage(EquipmentDefinitions.ItemUsage.Charges)
                .SetChargesCapitalNumber(3)
                // regains 1d3 expended charges daily at dawn
                .SetRecharge(RechargeRate.Dawn, 1, DieType.D3)
                .SetOutOfChargesConsequence(EquipmentDefinitions.ItemOutOfCharges.Persist)
                .AddFunctions(ChargePowerFunction(powerCharges, 1))
                .Build(),
            new MagicItemsContext.DeviceSpellLevels(),
            Resources.StaffOfWithering,
            [],
            BuildFrom(featureOnHit, false),
            BuildFrom(powerCharges, false));

        Register(item, ShopItemType.MagicItemRare);
    }

    private sealed class CustomBehaviorStaffOfWithering(
        FeatureDefinition feature,
        FeatureDefinitionPower powerWithered)
        : IPhysicalAttackBeforeHitConfirmedOnEnemy, IPhysicalAttackFinishedByMe
    {
        private readonly HashSet<GameLocationCharacter> _targets = [];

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
            if (rangedAttack ||
                !IsAttackWithItem(attackMode, StaffOfWitheringName) ||
                !ValidatorsWeapon.IsMelee(attackMode))
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;
            var staff = GetHeldDevice(rulesetAttacker, StaffOfWitheringName);

            if (staff == null || staff.RemainingCharges <= 0)
            {
                yield break;
            }

            var selected = -1;

            yield return attacker.MyReactToSelectOption(
                attacker,
                StaffOfWitheringName,
                $"CustomReaction{StaffOfWitheringName}Description".Formatted(Category.Reaction, defender.Name),
                [(Gui.Localize($"Reaction/&CustomReaction{StaffOfWitheringName}Wither"), true)],
                option => selected = option,
                0,
                battleManager);

            if (selected < 0)
            {
                yield break;
            }

            staff.SpendCharges(1);
            rulesetAttacker.LogCharacterUsedFeature(feature);
            _targets.Add(defender);
            actualEffectForms.Add(EffectFormBuilder.DamageForm(DamageTypeNecrotic, 2, DieType.D10));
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
            if (!_targets.Remove(defender) ||
                defender.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerWithered, attacker.RulesetCharacter);

            attacker.MyExecuteActionSpendPower(usablePower, defender);
        }
    }

    #endregion

    #region Dazzling Weapon

    private static void BuildDazzlingWeapons()
    {
        const int DC = 15;

        var conditionBlinded = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionBlinded, $"Condition{DazzlingWeaponName}Blinded")
            .SetParentCondition(ConditionDefinitions.ConditionBlinded)
            .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
            .AddToDB();

        // RAW 4 charges that regain 1d4 at dawn; here 4 uses that all return at dawn
        var powerDazzle = FeatureDefinitionPowerBuilder
            .Create($"Power{DazzlingWeaponName}")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Blindness)
            .SetUsesFixed(ActivationTime.Reaction, RechargeRate.Dawn, 1, 4)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Constitution,
                        false,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Constitution,
                        DC)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionBlinded, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.Blindness)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var featureReaction = FeatureDefinitionBuilder
            .Create($"Feature{DazzlingWeaponName}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureReaction.AddCustomSubFeatures(new PhysicalAttackFinishedOnMeDazzlingWeapon(powerDazzle));

        foreach (var (weaponName, weapon) in CustomWeaponsContext.WithAllMartialWeapons(DazzlingWeaponTypes))
        {
            var item = ItemDefinitionBuilder
                .Create(weapon, $"{DazzlingWeaponName}{weaponName}")
                .SetGuiPresentation(Category.Item,
                    Sprites.GetSprite(DazzlingWeaponName, Resources.DazzlingWeapon, 128))
                .SetItemRarity(ItemRarity.Rare)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .RequireAttunement()
                .SetGold(4000)
                .SetStaticProperties(WeaponPlus1, BuildFrom(featureReaction, false), BuildFrom(powerDazzle, false))
                .AddToDB();

            Register(item, ShopItemType.MagicItemRare);
        }
    }

    private sealed class PhysicalAttackFinishedOnMeDazzlingWeapon(FeatureDefinitionPower power)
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

            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                attacker.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                !IsWielding(rulesetDefender, DazzlingWeaponName) ||
                !defender.CanReact() ||
                !defender.CanPerceiveTarget(attacker))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(power, rulesetDefender);

            if (rulesetDefender.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            yield return defender.MyReactToUsePower(
                ActionDefinitions.Id.PowerReaction,
                usablePower,
                [attacker],
                attacker,
                DazzlingWeaponName,
                battleManager: battleManager);
        }
    }

    #endregion

    #region Mace of Disruption

    private static void BuildMaceOfDisruption()
    {
        const int DC = 15;

        AdditionalDamageTriggerCondition Trigger() => AdditionalDamageTriggerCondition.SpecificCharacterFamily;

        var additionalDamageUndead = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{MaceOfDisruptionName}Undead")
            .SetGuiPresentationNoContent(true)
            .SetNotificationTag(MaceOfDisruptionName)
            .SetDamageDice(DieType.D6, 2)
            .SetSpecificDamageType(DamageTypeRadiant)
            .SetTriggerCondition(Trigger())
            .SetRequiredCharacterFamily(CharacterFamilyDefinitions.Undead)
            .AddToDB();

        var additionalDamageFiend = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{MaceOfDisruptionName}Fiend")
            .SetGuiPresentationNoContent(true)
            .SetNotificationTag(MaceOfDisruptionName)
            .SetDamageDice(DieType.D6, 2)
            .SetSpecificDamageType(DamageTypeRadiant)
            .SetTriggerCondition(Trigger())
            .SetRequiredCharacterFamily(CharacterFamilyDefinitions.Fiend)
            .AddToDB();

        // RAW the target is also Frightened until the end of your next turn on a successful save
        var powerDestroy = FeatureDefinitionPowerBuilder
            .Create($"Power{MaceOfDisruptionName}Destroy")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.FingerOfDeath, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Wisdom,
                        false,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Wisdom,
                        DC)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetKillForm(KillCondition.Always)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.FingerOfDeath)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var featureDestroy = FeatureDefinitionBuilder
            .Create($"Feature{MaceOfDisruptionName}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureDestroy.AddCustomSubFeatures(new PhysicalAttackFinishedByMeMaceOfDisruption(powerDestroy));

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.Mace, MaceOfDisruptionName)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(MaceOfDisruptionName, Resources.MaceOfDisruption, 128))
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetGold(4000)
            .SetStaticProperties(
                BuildFrom(additionalDamageUndead, false),
                BuildFrom(additionalDamageFiend, false),
                BuildFrom(featureDestroy, false),
                BuildFrom(powerDestroy, false))
            .AddToDB();

        // the mace sheds bright light in a 20-foot radius and dim light for another 20 feet
        var lightSource = new LightSourceItemDescription(ItemDefinitions.DivineBladeWeapon.LightSourceItemDescription)
        {
            lightSourceType = LightSourceType.Basic,
            brightRange = 4,
            dimAdditionalRange = 4,
            color = new Color(1f, 0.95f, 0.8f),
            durationType = DurationType.Permanent,
            durationValue = 0
        };

        item.isLightSourceItem = true;
        item.lightSourceItemDefinition = lightSource;

        Register(item, ShopItemType.MagicItemRare);
    }

    private sealed class PhysicalAttackFinishedByMeMaceOfDisruption(FeatureDefinitionPower powerDestroy)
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
            var rulesetDefender = defender.RulesetCharacter;

            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                !IsAttackWithItem(attackMode, MaceOfDisruptionName) ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetDefender.CurrentHitPoints > 25 ||
                (rulesetDefender.CharacterFamily != CharacterFamilyDefinitions.Undead.Name &&
                 rulesetDefender.CharacterFamily != CharacterFamilyDefinitions.Fiend.Name))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerDestroy, attacker.RulesetCharacter);

            attacker.MyExecuteActionSpendPower(usablePower, defender);
        }
    }

    #endregion

    #region Javelin of Lightning

    private static void BuildJavelinOfLightning()
    {
        const int DC = 13;

        // RAW each hit can deal Lightning instead of Piercing; here the javelin always deals Lightning damage
        var weaponDescription = new WeaponDescription(ItemDefinitions.Javelin.WeaponDescription);

        // make sure the copy keeps the Thrown tag and the throwing ranges, or the javelin cannot be thrown
        weaponDescription.weaponTags = [.. ItemDefinitions.Javelin.WeaponDescription.WeaponTags];
        weaponDescription.reachRange = ItemDefinitions.Javelin.WeaponDescription.reachRange;
        weaponDescription.closeRange = ItemDefinitions.Javelin.WeaponDescription.closeRange;
        weaponDescription.maxRange = ItemDefinitions.Javelin.WeaponDescription.maxRange;

        weaponDescription.EffectDescription
            .GetFirstFormOfType(EffectForm.EffectFormType.Damage).DamageForm.damageType = DamageTypeLightning;

        var powerBolt = FeatureDefinitionPowerBuilder
            .Create($"Power{JavelinOfLightningName}")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.LightningBolt)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.Dawn)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Line, 24)
                    .ExcludeCaster()
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Dexterity,
                        false,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Dexterity,
                        DC)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypeLightning, 4, DieType.D6)
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.LightningBolt)
                    .Build())
            .AddToDB();

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.Javelin, JavelinOfLightningName)
            .SetGuiPresentation(Category.Item,
                Sprites.GetSprite(JavelinOfLightningName, Resources.JavelinOfLightning, 128))
            .SetItemRarity(ItemRarity.Uncommon)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .NoAttunement()
            .SetGold(500)
            .SetWeaponDescription(weaponDescription)
            .SetStaticProperties(BuildFrom(powerBolt, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemUncommon);
    }

    #endregion

    #region Tramontane Armor

    private static void BuildTramontaneArmors()
    {
        const int DC = 15;

        var movementAffinity = FeatureDefinitionMovementAffinityBuilder
            .Create(FeatureDefinitionMovementAffinitys.MovementAffinityFreedomOfMovement,
                $"MovementAffinity{TramontaneArmorName}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var conditionActive = ConditionDefinitionBuilder
            .Create($"Condition{TramontaneArmorName}Active")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetSilent(Silent.None)
            .AddToDB();

        // RAW the armor can be activated once until the next dawn
        var powerActivate = FeatureDefinitionPowerBuilder
            .Create($"Power{TramontaneArmorName}Activate")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Entangle)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.Dawn)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionActive))
                    .SetParticleEffectParameters(SpellDefinitions.Entangle)
                    .Build())
            .AddToDB();

        // RAW creatures of your choice in a 20-foot Emanation; here every enemy in it. The Grappled condition is the
        // game's own and is escaped by repeating the Strength save at the end of each of the target's turns
        var powerTendrils = FeatureDefinitionPowerBuilder
            .Create($"Power{TramontaneArmorName}Tendrils")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Entangle)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Sphere, 4)
                    .ExcludeCaster()
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Strength,
                        false,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Strength,
                        DC)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.DragToOrigin, 4)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(ConditionDefinitions.ConditionGrappled,
                                ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.Entangle)
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(ValidatorsCharacter.HasAnyOfConditions(conditionActive.Name)))
            .AddToDB();

        foreach (var (armorName, armor) in TramontaneArmorTypes)
        {
            var item = ItemDefinitionBuilder
                .Create(armor, $"{TramontaneArmorName}{armorName}")
                .SetGuiPresentation(Category.Item,
                    Sprites.GetSprite(TramontaneArmorName, Resources.TramontaneArmor, 128))
                .SetItemRarity(ItemRarity.VeryRare)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .RequireAttunement()
                .SetGold(15000)
                .SetStaticProperties(
                    BuildFrom(GetDefinition<FeatureDefinitionAttributeModifier>("AttributeModifierArmor+1"), false),
                    BuildFrom(movementAffinity, false),
                    BuildFrom(powerActivate, false),
                    BuildFrom(powerTendrils, false))
                .AddToDB();

            Register(item, ShopItemType.MagicItemVeryRare);
        }
    }

    #endregion

    #region Repulsion Shield

    private static void BuildRepulsionShield()
    {
        // RAW 4 charges that regain 1d4 at dawn; here 4 uses that all return at dawn
        var powerRepel = FeatureDefinitionPowerBuilder
            .Create($"Power{RepulsionShieldName}")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Thunderwave)
            .SetUsesFixed(ActivationTime.Reaction, RechargeRate.Dawn, 1, 4)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 2, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.PushFromOrigin, 3)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.Thunderwave)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var featureReaction = FeatureDefinitionBuilder
            .Create($"Feature{RepulsionShieldName}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureReaction.AddCustomSubFeatures(new PhysicalAttackFinishedOnMeRepulsionShield(powerRepel));

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.ShieldPlus1, RepulsionShieldName)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(RepulsionShieldName, Resources.RepulsionShield, 128))
            .SetItemRarity(ItemRarity.Uncommon)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .SetGold(2000)
            .SetStaticProperties(BuildFrom(featureReaction, false), BuildFrom(powerRepel, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemUncommon);
    }

    private sealed class PhysicalAttackFinishedOnMeRepulsionShield(FeatureDefinitionPower power)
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
            var rulesetAttacker = attacker.RulesetCharacter;

            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess))
            {
                yield break;
            }

            // the attack has to be a melee one made from within 5 feet. Monster and natural attacks are not items,
            // so anything that isn't ranged counts
            var isMelee = attackMode != null && (ValidatorsWeapon.IsMelee(attackMode) || !attackMode.Ranged);

            // "Large or smaller" creatures only
            if (!isMelee ||
                !attacker.IsWithinRange(defender, 1) ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetAttacker is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetAttacker.SizeDefinition == CharacterSizeDefinitions.Huge ||
                rulesetAttacker.SizeDefinition == CharacterSizeDefinitions.Gargantuan ||
                !defender.CanReact())
            {
                Main.Log($"RepulsionShield: skipped (melee={isMelee}, canReact={defender.CanReact()}, " +
                         $"adjacent={attacker.IsWithinRange(defender, 1)})");

                yield break;
            }

            var usablePower = PowerProvider.Get(power, rulesetDefender);

            if (rulesetDefender.GetRemainingUsesOfPower(usablePower) == 0)
            {
                Main.Log("RepulsionShield: no charges left");

                yield break;
            }

            Main.Log("RepulsionShield: asking for the reaction");

            yield return defender.MyReactToUsePower(
                ActionDefinitions.Id.PowerReaction,
                usablePower,
                [attacker],
                attacker,
                RepulsionShieldName,
                battleManager: battleManager);
        }
    }

    #endregion

    #region Thunderous Greatclub

    private static void BuildThunderousGreatclub()
    {
        var attributeStrength = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifier{ThunderousGreatclubName}")
            .SetGuiPresentation(Category.Feature)
            .SetModifier(AttributeModifierOperation.ForceIfBetter, AttributeDefinitions.Strength, 20)
            .AddToDB();

        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{ThunderousGreatclubName}")
            .SetGuiPresentation(Category.Feature)
            .SetNotificationTag(ThunderousGreatclubName)
            .SetDamageDice(DieType.D8, 1)
            .SetSpecificDamageType(DamageTypeThunder)
            .AddToDB();

        var powerClap = FeatureDefinitionPowerBuilder
            .Create($"Power{ThunderousGreatclubName}Clap")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Thunderwave)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Cone, ConeRange30)
                    .ExcludeCaster()
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Strength,
                        false,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Strength,
                        15)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(ConditionDefinitions.ConditionProne,
                                ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.Thunderwave)
                    .Build())
            .AddToDB();

        // RAW also opens a fissure and damages structures
        var powerEarthquake = FeatureDefinitionPowerBuilder
            .Create($"Power{ThunderousGreatclubName}Earthquake")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Earthquake)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.Dawn)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Sphere, 10, onlyGround: true)
                    .ExcludeCaster()
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Dexterity,
                        false,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Dexterity,
                        20)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(ConditionDefinitions.ConditionProne,
                                ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.Earthquake)
                    .Build())
            .AddToDB();

        // there is no Greatclub in the game, so this is built on the Club
        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.Club, ThunderousGreatclubName)
            .SetGuiPresentation(Category.Item,
                Sprites.GetSprite(ThunderousGreatclubName, Resources.ThunderousGreatclub, 128))
            .SetItemRarity(ItemRarity.VeryRare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetGold(15000)
            .SetStaticProperties(
                BuildFrom(attributeStrength, false),
                BuildFrom(additionalDamage, false),
                BuildFrom(powerClap, false),
                BuildFrom(powerEarthquake, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemVeryRare);
    }

    #endregion
}
