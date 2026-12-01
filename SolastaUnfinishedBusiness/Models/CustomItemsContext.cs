using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterClassDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.ItemDefinitions;


namespace SolastaUnfinishedBusiness.Models;

internal static class CustomItemsContext
{
    private static readonly Dictionary<string, TagsDefinitions.Criticity> Tags = [];
    private static ItemDefinition _helmOfAwareness;
    private static ItemDefinition _glovesOfThievery;
    private static readonly FeatureDefinitionAttributeModifier featureAllMagicThrownReturn = FeatureDefinitionAttributeModifierBuilder
        .Create($"AttributeModifierAllMagicThrownReturn")
        .SetGuiPresentationNoContent()
        .AddCustomSubFeatures(ReturningWeapon.AlwaysValid)
        .AddToDB();
    private static readonly ItemPropertyDescription itemPropertyAllMagicThrownReturn = ItemPropertyDescriptionBuilder
        .From(featureAllMagicThrownReturn, true)
        .Build();
    internal static ItemDefinition HelmOfAwareness => _helmOfAwareness ??= BuildHelmOfAwareness();
    internal static ItemDefinition GlovesOfThievery => _glovesOfThievery ??= BuildGlovesOfThievery();

    internal static void Load()
    {
        _helmOfAwareness ??= BuildHelmOfAwareness();
        _glovesOfThievery ??= BuildGlovesOfThievery();

        BuildDiamond1500();
        LoadAfterRestIdentify();

        SwitchAllowClubsToBeThrown();
        SwitchUniversalSylvanArmorAndLightbringer();
        SwitchMagicStaffFoci();
        SwitchAllMagicThrownReturn();
    }

    // material component for Shapechange, as the base game has no diamond worth 1,500 gp
    private static void BuildDiamond1500()
    {
        const string NAME = "Diamond1500GP";

        var original = GetDefinition<ItemDefinition>("1000_GP_Diamond");
        var diamond = ItemDefinitionBuilder
            .Create(original, NAME)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.Diamond1500GP, 128))
            .SetCosts(original.Costs.Select(x => x * 3 / 2).ToArray())
            .AddToDB();

        // sold wherever the 1,000 gp diamond is, otherwise by whoever sells other component gems
        var merchants = DatabaseRepository.GetDatabase<MerchantDefinition>().ToArray();

        if (!AddToMerchantsSelling(x => x == original))
        {
            string[] gems = ["500_GP_Ruby", "300_GP_Opal", "100_GP_Pearl", "50_GP_Sapphire"];

            AddToMerchantsSelling(x => gems.Contains(x.Name));
        }

        return;

        bool AddToMerchantsSelling(System.Func<ItemDefinition, bool> isMatch)
        {
            var added = false;

            foreach (var merchant in merchants)
            {
                var stock = merchant.StockUnitDescriptions
                    .FirstOrDefault(x => x.ItemDefinition && isMatch(x.ItemDefinition));

                if (stock == null)
                {
                    continue;
                }

                merchant.StockUnitDescriptions.Add(StockUnitDescriptionBuilder.From(stock).SetItem(diamond).Build());
                added = true;
            }

            return added;
        }
    }

    private static ItemDefinition BuildHelmOfAwareness()
    {
        var item = ItemDefinitionBuilder
            .Create("HelmOfAwareness")
            .SetGuiPresentation(Category.Item, HelmOfComprehendingLanguages)
            .SetItemPresentation(HelmOfComprehendingLanguages)
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .RequireAttunement()
            .SetSlotTypes(SlotTypeDefinitions.HeadSlot, SlotTypeDefinitions.ContainerSlot)
            .SetSlotsWhereActive(SlotTypeDefinitions.HeadSlot)
            .SetGold(1250)
            .SetWeight(2)
            .SetStaticProperties(
                ItemPropertyDescriptionsContext.BuildFrom(
                    FeatureDefinitionCombatAffinitys.CombatAffinityEagerForBattle, false),
                ItemPropertyDescriptionsContext.BuildFrom(
                    FeatureDefinitionPerceptionAffinityBuilder
                        .Create("PerceptionAffinityHelmOfAwareness")
                        .SetGuiPresentation(Gui.NoLocalization,
                            "Feature/&PerceptionAffinityHelmOfAwarenessDescription")
                        .CannotBeSurprised()
                        .AddToDB(),
                    false))
            .AddToDB();

        item.inDungeonEditor = Main.Settings.AddNewWeaponsAndRecipesToEditor;

        MerchantContext.AddItem(item, ShopItemType.MagicItemRare);
        return item;
    }

    private static ItemDefinition BuildGlovesOfThievery()
    {
        var item = ItemDefinitionBuilder
            .Create("GlovesOfThievery")
            .SetGuiPresentation(Category.Item, GlovesOfMissileSnaring)
            .SetItemPresentation(GlovesOfMissileSnaring)
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Uncommon)
            .MakeMagical()
            .NoAttunement()
            .SetSlotTypes(SlotTypeDefinitions.GlovesSlot, SlotTypeDefinitions.ContainerSlot)
            .SetSlotsWhereActive(SlotTypeDefinitions.GlovesSlot)
            .SetGold(120)
            .SetWeight(0.5f)
            .SetStaticProperties(ItemPropertyDescriptionsContext
                .BuildFrom(
                    FeatureDefinitionAbilityCheckAffinityBuilder
                        .Create("AbilityCheckAffinityGlovesOfThievery")
                        .SetGuiPresentation("GlovesOfThievery", Category.Item, Gui.NoLocalization)
                        .BuildAndSetAffinityGroups(
                            CharacterAbilityCheckAffinity.None,
                            DieType.D1, 5,
                            AbilityCheckGroupOperation.AddDie,
                            (AttributeDefinitions.Dexterity, SkillDefinitions.SleightOfHand),
                            (AttributeDefinitions.Dexterity, ToolDefinitions.ThievesToolsType))
                        .AddToDB(), false))
            .AddToDB();

        item.inDungeonEditor = Main.Settings.AddNewWeaponsAndRecipesToEditor;

        MerchantContext.AddItem(item, ShopItemType.MagicItemUncommon);
        return item;
    }

    private static void LoadAfterRestIdentify()
    {
        const string AfterRestIdentifyName = "PowerAfterRestIdentify";

        RestActivityDefinitionBuilder
            .Create("RestActivityShortRestIdentify")
            .SetGuiPresentation(AfterRestIdentifyName, Category.Feature)
            .AddCustomSubFeatures(new ValidateRestActivity(false, false))
            .SetRestData(
                RestDefinitions.RestStage.AfterRest,
                RestType.ShortRest,
                RestActivityDefinition.ActivityCondition.None,
                PowerBundleContext.UseCustomRestPowerFunctorName,
                AfterRestIdentifyName)
            .AddToDB();

        RestActivityDefinitionBuilder
            .Create("RestActivityLongRestIdentify")
            .SetGuiPresentation(AfterRestIdentifyName, Category.Feature)
            .AddCustomSubFeatures(new ValidateRestActivity(false, false))
            .SetRestData(
                RestDefinitions.RestStage.AfterRest,
                RestType.LongRest,
                RestActivityDefinition.ActivityCondition.None,
                PowerBundleContext.UseCustomRestPowerFunctorName,
                AfterRestIdentifyName)
            .AddToDB();

        var afterRestIdentifyCondition = ConditionDefinitionBuilder
            .Create("AfterRestIdentify")
            .SetGuiPresentation(Category.Condition)
            .AddCustomSubFeatures(OnConditionAddedOrRemovedIdentifyItems.Mark)
            .AddToDB();

        FeatureDefinitionPowerBuilder
            .Create(AfterRestIdentifyName)
            .SetGuiPresentation(Category.Feature, hidden: true)
            .AddCustomSubFeatures(CanIdentifyOnRest.Mark)
            .SetUsesFixed(ActivationTime.Rest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(
                        Side.Ally,
                        RangeType.Self,
                        1,
                        TargetType.Self)
                    .SetDurationData(
                        DurationType.Minute,
                        1)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(
                                afterRestIdentifyCondition,
                                ConditionForm.ConditionOperation.Add)
                            .Build())
                    .Build())
            .AddToDB();
    }

    internal static void SwitchAllowClubsToBeThrown()
    {
        var db = DatabaseRepository.GetDatabase<ItemDefinition>();

        foreach (var itemDefinition in db
                     .Where(x => x.IsWeapon &&
                                 x.WeaponDescription.WeaponTypeDefinition == WeaponTypeDefinitions.ClubType))
        {
            if (Main.Settings.AllowClubsToBeThrown)
            {
                itemDefinition.WeaponDescription.WeaponTags.Add(TagsDefinitions.WeaponTagThrown);
                itemDefinition.WeaponDescription.maxRange = 10;
            }
            else
            {
                itemDefinition.WeaponDescription.WeaponTags.Remove(TagsDefinitions.WeaponTagThrown);
                itemDefinition.WeaponDescription.maxRange = 5;
            }
        }
    }

    internal static void SwitchUniversalSylvanArmorAndLightbringer()
    {
        GreenmageArmor.RequiredAttunementClasses.Clear();
        WizardClothes_Alternate.RequiredAttunementClasses.Clear();

        if (Main.Settings.AllowAnyClassToWearSylvanArmor)
        {
            return;
        }

        var allowedClasses = new[] { Wizard, Sorcerer, Warlock };

        GreenmageArmor.RequiredAttunementClasses.AddRange(allowedClasses);
        WizardClothes_Alternate.RequiredAttunementClasses.AddRange(allowedClasses);
    }

    internal static void SwitchMagicStaffFoci()
    {
        if (!Main.Settings.MakeAllMagicStaveArcaneFoci)
        {
            return;
        }

        foreach (var item in DatabaseRepository.GetDatabase<ItemDefinition>()
                     .Where(x => x.IsWeapon) // WeaponDescription could be null
                     .Where(x => x.WeaponDescription.WeaponType == EquipmentDefinitions.WeaponTypeQuarterstaff)
                     .Where(x => x.Magical && !x.Name.Contains("OfHealing")))
        {
            item.IsFocusItem = true;
            item.FocusItemDescription.focusType = EquipmentDefinitions.FocusType.Arcane;
        }
    }

    internal static void SwitchAllMagicThrownReturn()
    {
        foreach (var item in DatabaseRepository.GetDatabase<ItemDefinition>()
                     .Where(x => x.IsWeapon &&
                                 x.Magical &&
                                 x.WeaponDescription.WeaponTags.Contains("Thrown")))
        {
            bool hasProperty = item.StaticProperties
                    .Exists(p => p.FeatureDefinition.Name.Contains("AttributeModifierAllMagicThrownReturn"));

            if (Main.Settings.AllMagicThrownReturn)
            {
                // ENABLED → add if missing
                if (!hasProperty)
                {
                    item.staticProperties.Add(itemPropertyAllMagicThrownReturn);
                }
            }
            else
            {
                // DISABLED → remove if present
                if (hasProperty)
                {
                    item.staticProperties
                            .RemoveAll(p => p.FeatureDefinition.Name.Contains("AttributeModifierAllMagicThrownReturn"));
                }
            }
        }
    }

    internal static bool IsAttackModeInvalid(RulesetCharacter character, RulesetAttackMode mode)
    {
        if (character is not RulesetCharacterHero hero)
        {
            return false;
        }

        return IsHandCrossbowUseInvalid(mode.sourceObject as RulesetItem, hero,
            hero.GetItemInSlot(EquipmentDefinitions.SlotTypeMainHand),
            hero.GetItemInSlot(EquipmentDefinitions.SlotTypeOffHand));
    }

    internal static bool IsHandCrossbowUseInvalid(
        RulesetItem item,
        RulesetCharacterHero hero,
        RulesetItem main,
        RulesetItem off)
    {
        if (Main.Settings.IgnoreHandXbowFreeHandRequirements)
        {
            return false;
        }

        if (item == null || hero == null)
        {
            return false;
        }

        // Crossbow Expert (2024) can load without a free hand
        if (Feats.Feats2024.IgnoresCrossbowLoading(item, hero))
        {
            return false;
        }

        Tags.Clear();
        item.FillTags(Tags, hero, true);

        if (!Tags.ContainsKey(TagsDefinitions.WeaponTagAmmunition) ||
            Tags.ContainsKey(TagsDefinitions.WeaponTagTwoHanded))
        {
            return false;
        }

        if (main == item && off != null)
        {
            return true;
        }

        return off == item
               && main != null
               && main.ItemDefinition.WeaponDescription?.WeaponType != WeaponTypeDefinitions.UnarmedStrikeType.Name;
    }


    private sealed class CanIdentifyOnRest : IValidatePowerUse
    {
        private CanIdentifyOnRest()
        {
        }

        public static CanIdentifyOnRest Mark { get; } = new();

        public bool CanUsePower(RulesetCharacter character, FeatureDefinitionPower power)
        {
            //does this work properly for wild-shaped heroes?
            if (character is not RulesetCharacterHero hero)
            {
                return false;
            }

            return Main.Settings.IdentifyAfterRest && hero.HasNonIdentifiedItems();
        }
    }

    private sealed class OnConditionAddedOrRemovedIdentifyItems : IOnConditionAddedOrRemoved
    {
        public static OnConditionAddedOrRemovedIdentifyItems Mark { get; } = new();

        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            target.GetOriginalHero()?.AutoIdentifyInventoryItems();
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // empty
        }
    }

    /**Called right before items are dropped as loot from this monster*/
    public static List<RulesetItem> ModifyDroppedItems(RulesetCharacterMonster monster)
    {
        var spellbook = SpellbookContext.TryDropSpellbook(monster);
        if (spellbook != null)
        {
            var items = monster.DroppedItems.ToList();
            items.Add(spellbook);
            return items;
        }

        return monster.DroppedItems;
    }
}
