using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Feats;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterClassDefinitions;
using static SolastaUnfinishedBusiness.Models.ItemPropertyDescriptionsContext;
using Color = UnityEngine.Color;

namespace SolastaUnfinishedBusiness.Models;

// Amulet of Retributive Healing, Goggles of Foe-Finding, Ring of Dedicated Focus, Ring of Warmth, Silencing Satchel,
// Staff of Skulls, Troll's Blood Elixir and Manifold Tool
internal static class MoreMagicItemsContext
{
    private const string AmuletName = "AmuletOfRetributiveHealing";
    private const string ManifoldToolName = "ManifoldTool";
    private const string SilencedConditionName = "ConditionSilencingSatchelCursed";

    private const int SilencingSatchelRange = 12; // 60 ft
    private const int SilencingSatchelSaveDC = 15;
    private const int StaffOfSkullsReactionRange = 6; // 30 ft
    private const int StaffOfSkullsPulverizingRange = 12; // 60 ft, "a Humanoid you can see"
    private const int StaffOfSkullsPulverizingSaveDC = 17;

    // one trigger per healing effect: "when you restore Hit Points to one other creature"
    private static readonly ConditionalWeakTable<RulesetEffect, object> AmuletTriggeredEffects = new();

    internal static readonly List<ItemDefinition> AllItems = [];

    internal static void Load()
    {
        BuildAmuletOfRetributiveHealing();
        BuildGogglesOfFoeFinding();
        BuildRingOfDedicatedFocus();
        BuildRingOfWarmth();
        BuildSilencingSatchel();
        BuildStaffsOfSkulls();
        BuildTrollsBloodElixirs();
        BuildManifoldTool();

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

    private static DeviceFunctionDescription AtWillSpellFunction(SpellDefinition spell)
    {
        return new DeviceFunctionDescriptionBuilder()
            .SetUsage(useAffinity: DeviceFunctionDescription.FunctionUseAffinity.AtWill)
            .SetSpell(spell)
            .Build();
    }

    private static DeviceFunctionDescription DailyPowerFunction(FeatureDefinitionPower power)
    {
        return new DeviceFunctionDescriptionBuilder()
            .SetUsage(useAffinity: DeviceFunctionDescription.FunctionUseAffinity.IterationPerRecharge)
            .SetPower(power)
            .Build();
    }

    private static DeviceFunctionDescription AtWillPowerFunction(FeatureDefinitionPower power)
    {
        return new DeviceFunctionDescriptionBuilder()
            .SetUsage(useAffinity: DeviceFunctionDescription.FunctionUseAffinity.AtWill)
            .SetPower(power)
            .Build();
    }

    private static DeviceFunctionDescription ChargePowerFunction(FeatureDefinitionPower power, int charges)
    {
        return new DeviceFunctionDescriptionBuilder()
            .SetUsage(
                EquipmentDefinitions.ItemUsage.Charges,
                DeviceFunctionDescription.FunctionUseAffinity.ChargeCost,
                charges)
            .SetPower(power)
            .Build();
    }

    private static RulesetItemDevice GetEquippedDevice(RulesetCharacter character, string itemName)
    {
        return character.GetOriginalHero()?.CharacterInventory.InventorySlotsByName.Values
            .Where(x => x.SlotTypeDefinition != SlotTypeDefinitions.ContainerSlot)
            .Select(x => x.EquipedItem)
            .OfType<RulesetItemDevice>()
            .FirstOrDefault(x => x.ItemDefinition.Name == itemName);
    }

    #region Amulet of Retributive Healing

    private static void BuildAmuletOfRetributiveHealing()
    {
        // the charges live on the item; this hidden function is what makes the item show and recharge them
        var powerCharges = FeatureDefinitionPowerBuilder
            .Create($"Power{AmuletName}Charges")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var featureRetributiveHealing = FeatureDefinitionBuilder
            .Create($"Feature{AmuletName}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureRetributiveHealing.AddCustomSubFeatures(new HealingAppliedByMeAmulet(featureRetributiveHealing));

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.AmuletOfHealth, AmuletName)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(AmuletName, Resources.AmuletOfRetributiveHealing, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetGold(4000)
            .SetUsableDeviceDescription(
                new UsableDeviceDescriptionBuilder()
                    .SetUsage(EquipmentDefinitions.ItemUsage.Charges)
                    .SetChargesCapitalNumber(3)
                    .SetRecharge(RechargeRate.Dawn, 1, DieType.D4)
                    .SetOutOfChargesConsequence(EquipmentDefinitions.ItemOutOfCharges.Persist)
                    .AddFunctions(ChargePowerFunction(powerCharges, 1))
                    .Build())
            .SetStaticProperties(
                BuildFrom(featureRetributiveHealing, false),
                BuildFrom(powerCharges, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemRare);
    }

    // called after healing is applied: RAW "when you restore Hit Points to one other creature, you can expend 1 charge
    // to regain the same amount". Only the first creature healed by an effect counts and the charge is spent
    // automatically while any remain
    private sealed class HealingAppliedByMeAmulet(FeatureDefinition feature) : IHealingAppliedByMe
    {
        public void OnHealingApplied(
            RulesetCharacter healer, RulesetCharacter target, int healedAmount, RulesetEffect activeEffect)
        {
            if (healer == target ||
                healedAmount <= 0 ||
                activeEffect == null ||
                healer is not { IsDeadOrDyingOrUnconscious: false } ||
                AmuletTriggeredEffects.TryGetValue(activeEffect, out _))
            {
                return;
            }

            var amulet = GetEquippedDevice(healer, AmuletName);

            if (amulet == null || amulet.RemainingCharges <= 0)
            {
                return;
            }

            AmuletTriggeredEffects.Add(activeEffect, null);
            amulet.SpendCharges(1);
            healer.ReceiveHealing(healedAmount, true, healer.Guid);
            healer.LogCharacterUsedFeature(feature);
        }
    }

    #endregion

    #region Goggles of Foe-Finding

    private static void BuildGogglesOfFoeFinding()
    {
        const string NAME = "GogglesOfFoeFinding";

        // RAW weapon attacks only; here the wearer ignores Half and Three-Quarters Cover while any ranged weapon
        // attack is available, which also covers ranged spell attacks
        var combatAffinity = FeatureDefinitionCombatAffinityBuilder
            .Create($"CombatAffinity{NAME}")
            .SetGuiPresentation(Category.Feature)
            .SetIgnoreCover()
            .AddCustomSubFeatures(new ValidateDefinitionApplication(ValidatorsCharacter.HasDeadeyeRangedWeapon))
            .AddToDB();

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.HelmOfComprehendingLanguages, NAME)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.GogglesOfFoeFinding, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetSlotTypes(SlotTypeDefinitions.HeadSlot, SlotTypeDefinitions.ContainerSlot)
            .SetSlotsWhereActive(SlotTypeDefinitions.HeadSlot)
            .SetGold(4000)
            .SetWeight(0.5f)
            .SetStaticProperties(BuildFrom(combatAffinity, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemRare);
    }

    #endregion

    #region Ring of Dedicated Focus

    private static void BuildRingOfDedicatedFocus()
    {
        const string NAME = "RingOfDedicatedFocus";

        var featureDedicatedFocus = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureDedicatedFocus.AddCustomSubFeatures(new ConcentrationCheckFailedRingOfDedicatedFocus(featureDedicatedFocus));

        var item = ItemDefinitionBuilder
            .Create(GetDefinition<ItemDefinition>("RingOfNecroticResistance"), NAME)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.RingOfDedicatedFocus, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Uncommon)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetGold(400)
            .SetStaticProperties(BuildFrom(featureDedicatedFocus, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemUncommon);
    }

    // RAW the wearer picks up to two unexpended Hit Dice; here they are rolled one at a time, only while the save is
    // still failing, and the rolled Hit Dice are expended
    private sealed class ConcentrationCheckFailedRingOfDedicatedFocus(FeatureDefinition feature)
        : IModifyConcentrationCheckOutcome
    {
        public void OnConcentrationCheckFailed(
            RulesetCharacter character, int saveDC, ref RollOutcome outcome, ref int totalRoll, ref int modifier)
        {
            if (character.GetOriginalHero() is not { } hero)
            {
                return;
            }

            var bonus = 0;

            for (var i = 0; i < 2 && totalRoll + bonus < saveDC; i++)
            {
                var dieType = ArcanaUnleashedFeats.ExpendHitDie(hero);

                if (dieType == DieType.D1)
                {
                    break;
                }

                bonus += RollDie(dieType, AdvantageType.None, out _, out _);
            }

            if (bonus == 0)
            {
                return;
            }

            totalRoll += bonus;
            modifier += bonus;
            hero.LogCharacterUsedFeature(feature);

            if (totalRoll >= saveDC)
            {
                outcome = RollOutcome.Success;
            }
        }
    }

    #endregion

    #region Ring of Warmth

    private static void BuildRingOfWarmth()
    {
        const string NAME = "RingOfWarmth";

        var reduceDamage = FeatureDefinitionReduceDamageBuilder
            .Create($"ReduceDamage{NAME}")
            .SetGuiPresentation(Category.Feature)
            .SetAlwaysActiveReducedDamage(
                (_, _) => RollDie(DieType.D8, AdvantageType.None, out _, out _) +
                          RollDie(DieType.D8, AdvantageType.None, out _, out _),
                DamageTypeCold)
            .AddToDB();

        // the game's cold weather conditions: Chilled (moderate cold) and Frozen (extreme cold)
        var conditionAffinityChilled = FeatureDefinitionConditionAffinityBuilder
            .Create(FeatureDefinitionConditionAffinitys.ConditionAffinityWeatherChilledImmunity,
                $"ConditionAffinity{NAME}Chilled")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var conditionAffinityFrozen = FeatureDefinitionConditionAffinityBuilder
            .Create(FeatureDefinitionConditionAffinitys.ConditionAffinityWeatherFrozenImmunity,
                $"ConditionAffinity{NAME}Frozen")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var item = ItemDefinitionBuilder
            .Create(GetDefinition<ItemDefinition>("RingOfColdResistance"), NAME)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.RingOfWarmth, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Uncommon)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetGold(400)
            .SetStaticProperties(
                BuildFrom(reduceDamage, false),
                BuildFrom(conditionAffinityChilled, false),
                BuildFrom(conditionAffinityFrozen, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemUncommon);
    }

    #endregion

    #region Silencing Satchel

    private static void BuildSilencingSatchel()
    {
        const string NAME = "SilencingSatchel";

        // the cursed creature can't cast spells with a Verbal component (see ValidateSilencingSatchel); the DC 15
        // Charisma save is repeated at the end of each of its turns
        var conditionCursed = ConditionDefinitionBuilder
            .Create(SilencedConditionName)
            .SetGuiPresentation(Category.Condition, GetDefinition<ConditionDefinition>("ConditionSilenced"))
            .SetConditionType(ConditionType.Detrimental)
            .SetSilent(Silent.None)
            .AddToDB();

        var powerSilencingHex = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}SilencingHex")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Silence)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, SilencingSatchelRange, TargetType.IndividualsUnique)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Charisma,
                        false,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Charisma,
                        SilencingSatchelSaveDC)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionCursed, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.Silence)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.ComponentPouch, NAME)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.SilencingSatchel, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Uncommon)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .NoAttunement()
            .SetGold(400)
            .SetUsableDeviceDescription(
                new UsableDeviceDescriptionBuilder()
                    .SetUsage(EquipmentDefinitions.ItemUsage.Charges)
                    .SetChargesCapitalNumber(3)
                    .SetRecharge(RechargeRate.Dawn, 1, DieType.D3)
                    .SetOutOfChargesConsequence(EquipmentDefinitions.ItemOutOfCharges.Persist)
                    .SetSaveDc(SilencingSatchelSaveDC)
                    .AddFunctions(ChargePowerFunction(powerSilencingHex, 1))
                    .Build())
            .AddToDB();

        Register(item, ShopItemType.MagicItemUncommon);
    }

    // called from the RulesetCharacter.IsComponentVerbalValid patch
    internal static void ValidateSilencingSatchel(RulesetCharacter caster, ref bool result, ref string failure)
    {
        if (!result || !caster.HasConditionOfType(SilencedConditionName))
        {
            return;
        }

        result = false;
        failure = "Failure/&FailureFlagSilencingSatchelVerbalComponent";
    }

    #endregion

    #region Staff of Skulls

    private static void BuildStaffsOfSkulls()
    {
        const string NAME = "StaffOfSkulls";

        var attunementClasses = new[]
            {
                Bard, Cleric, Druid, Paladin, Ranger, Sorcerer, Warlock, Wizard, InventorClass.Class
            }
            .Where(x => x)
            .ToArray();

        // Ominous
        var abilityCheckAffinityIntimidation = FeatureDefinitionAbilityCheckAffinityBuilder
            .Create($"AbilityCheckAffinity{NAME}Intimidation")
            .SetGuiPresentation(Category.Feature)
            .BuildAndSetAffinityGroups(
                CharacterAbilityCheckAffinity.Advantage,
                DieType.D1,
                0,
                AbilityCheckGroupOperation.AddDie,
                (AttributeDefinitions.Charisma, SkillDefinitions.Intimidation))
            .AddToDB();

        var ominous = BuildStaffOfSkulls(
            $"{NAME}Ominous", ItemRarity.Uncommon, 400,
            new UsableDeviceDescriptionBuilder()
                .SetSaveDc(EffectHelpers.BasedOnUser)
                .SetMagicAttackBonus(EffectHelpers.BasedOnUser)
                .AddFunctions(AtWillSpellFunction(SpellDefinitions.ChillTouch))
                .Build(),
            attunementClasses,
            BuildFrom(abilityCheckAffinityIntimidation, false));

        // the eye sockets glow green and shed Dim Light in a 5-foot radius
        ominous.isLightSourceItem = true;
        ominous.lightSourceItemDefinition =
            new LightSourceItemDescription(ItemDefinitions.DivineBladeWeapon.LightSourceItemDescription)
            {
                lightSourceType = LightSourceType.Sun,
                brightRange = 0,
                dimAdditionalRange = 1,
                color = new Color(0.45f, 1f, 0.45f),
                durationType = DurationType.Permanent,
                durationValue = 0
            };

        Register(ominous, ShopItemType.MagicItemUncommon);

        // Chattering
        var featureChattering = FeatureDefinitionBuilder
            .Create($"Feature{NAME}Chattering")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureChattering.AddCustomSubFeatures(new PhysicalAttackInitiatedOnMeOrAllyChattering(featureChattering));

        var chattering = BuildStaffOfSkulls(
            $"{NAME}Chattering", ItemRarity.Rare, 4000,
            new UsableDeviceDescriptionBuilder().Build(),
            attunementClasses,
            BuildFrom(featureChattering, false));

        Register(chattering, ShopItemType.MagicItemRare);

        // Pulverizing
        var powerPulverizing = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Pulverizing")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.HoldPerson)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.Dawn)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(
                        Side.All, RangeType.Distance, StaffOfSkullsPulverizingRange, TargetType.IndividualsUnique)
                    .SetRestrictedCreatureFamilies(CharacterFamilyDefinitions.Humanoid.Name)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Constitution,
                        false,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Constitution,
                        StaffOfSkullsPulverizingSaveDC)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypeNecrotic, 10, DieType.D8)
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(ConditionDefinitions.ConditionProne, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.VampiricTouch)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var pulverizing = BuildStaffOfSkulls(
            $"{NAME}Pulverizing", ItemRarity.VeryRare, 40000,
            new UsableDeviceDescriptionBuilder()
                .SetSaveDc(StaffOfSkullsPulverizingSaveDC)
                .AddFunctions(DailyPowerFunction(powerPulverizing))
                .Build(),
            attunementClasses);

        Register(pulverizing, ShopItemType.MagicItemVeryRare);
    }

    private static ItemDefinition BuildStaffOfSkulls(
        string name,
        ItemRarity rarity,
        int gold,
        UsableDeviceDescription usableDeviceDescription,
        CharacterClassDefinition[] attunementClasses,
        params ItemPropertyDescription[] properties)
    {
        return ItemDefinitionBuilder
            .Create(ItemDefinitions.StaffOfFire, name)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite("StaffOfSkulls", Resources.StaffOfSkulls, 128))
            .SetItemRarity(rarity)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement(attunementClasses)
            .SetGold(gold)
            .SetUsableDeviceDescription(usableDeviceDescription)
            .SetStaticProperties(properties)
            .AddToDB();
    }

    // RAW any creature you can see within 30 feet making an attack roll; here weapon attacks made by enemies
    private sealed class PhysicalAttackInitiatedOnMeOrAllyChattering(FeatureDefinition feature)
        : IPhysicalAttackInitiatedOnMeOrAlly
    {
        private const string ReactionType = "StaffOfSkullsChattering";

        public IEnumerator OnPhysicalAttackInitiatedOnMeOrAlly(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            ActionModifier attackModifier,
            RulesetAttackMode attackMode)
        {
            if (!helper.CanReact() ||
                !attacker.IsOppositeSide(helper.Side) ||
                !helper.IsWithinRange(attacker, StaffOfSkullsReactionRange) ||
                !helper.CanPerceiveTarget(attacker))
            {
                yield break;
            }

            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                helper,
                ReactionType,
                $"CustomReaction{ReactionType}Description".Formatted(Category.Reaction, attacker.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                helper.SpendActionType(ActionDefinitions.ActionType.Reaction);
                attackModifier.AttackAdvantageTrends.Add(
                    new TrendInfo(-1, FeatureSourceType.Equipment, feature.Name, feature));
                helper.RulesetCharacter.LogCharacterUsedFeature(feature);
            }
        }
    }

    #endregion

    #region Troll's Blood Elixir

    private static void BuildTrollsBloodElixirs()
    {
        const string NAME = "TrollsBloodElixir";

        (string suffix, ItemRarity rarity, int hitPoints, int gold)[] tiers =
        [
            ("", ItemRarity.Uncommon, 2, 100),
            ("Greater", ItemRarity.Rare, 4, 500),
            ("Superior", ItemRarity.VeryRare, 6, 5000),
            ("Supreme", ItemRarity.Legendary, 8, 50000)
        ];

        foreach (var (suffix, rarity, hitPoints, gold) in tiers)
        {
            var name = $"{NAME}{suffix}";

            // regained at the start of each of the drinker's turns for 1 minute
            var conditionRegeneration = ConditionDefinitionBuilder
                .Create($"Condition{name}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHeroism)
                .SetSilent(Silent.None)
                .SetRecurrentEffectForms(
                    EffectFormBuilder
                        .Create()
                        .SetHealingForm(
                            HealingComputation.Dice, hitPoints, DieType.D1, 0, false, HealingCap.MaximumHitPoints)
                        .Build())
                .AddToDB();

            var powerDrink = FeatureDefinitionPowerBuilder
                .Create($"Power{name}Drink")
                .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerFunctionGoodberryHealing)
                .SetUsesFixed(ActivationTime.Action)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Minute, 1)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .SetEffectForms(
                            EffectFormBuilder
                                .Create()
                                .SetHealingForm(
                                    HealingComputation.Dice, hitPoints, DieType.D1, 0, false,
                                    HealingCap.MaximumHitPoints)
                                .Build(),
                            EffectFormBuilder.ConditionForm(conditionRegeneration))
                        .SetParticleEffectParameters(SpellDefinitions.CureWounds)
                        .Build())
                .SetUniqueInstance()
                .AddToDB();

            var item = ItemDefinitionBuilder
                .Create(ItemDefinitions.PotionOfHealing, name)
                .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.TrollsBloodElixir, 128))
                .SetItemRarity(rarity)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .SetFoodDescription(new FoodDescription { nutritiveCapacity = 0, perishable = true })
                .SetUsableDeviceDescription(powerDrink)
                .SetGold(gold)
                .AddToDB();

            Register(item, rarity switch
            {
                ItemRarity.Uncommon => ShopItemType.MagicItemUncommon,
                ItemRarity.Rare => ShopItemType.MagicItemRare,
                ItemRarity.VeryRare => ShopItemType.MagicItemVeryRare,
                _ => ShopItemType.MagicItemLegendary
            });
        }
    }

    #endregion

    #region Manifold Tool

    private static void BuildManifoldTool()
    {
        // Solasta only has a handful of Artisan's Tools types
        (string suffix, ToolTypeDefinition toolType)[] tools =
        [
            ("SmithsTools", ToolTypeDefinitions.ArtisanToolSmithToolsType),
            ("HerbalismKit", ToolTypeDefinitions.HerbalismKitType),
            ("PoisonersKit", ToolTypeDefinitions.PoisonersKitType),
            ("ScrollKit", ToolTypeDefinitions.ScrollKitType),
            ("EnchantingTool", ToolTypeDefinitions.EnchantingToolType)
        ];

        var conditions = new List<ConditionDefinition>();

        foreach (var (suffix, toolType) in tools)
        {
            // the proficiency only applies while the Manifold Tool is held
            var proficiency = FeatureDefinitionProficiencyBuilder
                .Create($"Proficiency{ManifoldToolName}{suffix}")
                .SetGuiPresentationNoContent(true)
                .SetProficiencies(ProficiencyType.ToolOrExpertise, toolType.Name)
                .AddCustomSubFeatures(new ValidateDefinitionApplication(HasManifoldTool))
                .AddToDB();

            conditions.Add(
                ConditionDefinitionBuilder
                    .Create($"Condition{ManifoldToolName}{suffix}")
                    .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
                    .SetSilent(Silent.WhenAddedOrRemoved)
                    .SetFeatures(proficiency)
                    .AddToDB());
        }

        var functions = new List<DeviceFunctionDescription>();

        for (var i = 0; i < tools.Length; i++)
        {
            var forms = new List<EffectForm>();

            for (var j = 0; j < tools.Length; j++)
            {
                forms.Add(EffectFormBuilder.ConditionForm(
                    conditions[j],
                    j == i ? ConditionForm.ConditionOperation.Add : ConditionForm.ConditionOperation.Remove));
            }

            var power = FeatureDefinitionPowerBuilder
                .Create($"Power{ManifoldToolName}{tools[i].suffix}")
                .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerFunctionGoodberryHealingOther)
                .SetUsesFixed(ActivationTime.Action)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Permanent)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .SetEffectForms([.. forms])
                        .Build())
                .AddToDB();

            functions.Add(AtWillPowerFunction(power));
        }

        // a held item, like the Orb of Sorcery
        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.ArtisanToolSmithTools, ManifoldToolName)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(ManifoldToolName, Resources.ManifoldTool, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Common)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetSlotTypes(
                SlotTypeDefinitions.MainHandSlot, SlotTypeDefinitions.OffHandSlot, SlotTypeDefinitions.ContainerSlot)
            .SetSlotsWhereActive(SlotTypeDefinitions.MainHandSlot, SlotTypeDefinitions.OffHandSlot)
            .SetGold(100)
            .SetUsableDeviceDescription(new UsableDeviceDescriptionBuilder().AddFunctions([.. functions]).Build())
            .AddToDB();

        Register(item, ShopItemType.MagicItemCommon);
    }

    private static bool HasManifoldTool(RulesetCharacter character)
    {
        return GetEquippedDevice(character, ManifoldToolName) != null;
    }

    #endregion
}
