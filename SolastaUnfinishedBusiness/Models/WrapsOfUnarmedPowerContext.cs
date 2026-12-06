using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Models.ItemPropertyDescriptionsContext;

namespace SolastaUnfinishedBusiness.Models;

// Wraps of Unarmed Power (+1 Uncommon, +2 Rare, +3 Very Rare)
internal static class WrapsOfUnarmedPowerContext
{
    private const string Name = "WrapsOfUnarmedPower";

    internal static void Load()
    {
        var actionAffinityToggle = FeatureDefinitionActionAffinityBuilder
            .Create(FeatureDefinitionActionAffinitys.ActionAffinitySorcererMetamagicToggle,
                $"ActionAffinity{Name}Toggle")
            .SetGuiPresentation(Category.Feature)
            .SetAuthorizedActions((ActionDefinitions.Id)ExtraActionId.WrapsOfUnarmedPowerToggle)
            .AddToDB();

        (int bonus, ItemRarity rarity, int gold, ShopItemType shop)[] variants =
        [
            (1, ItemRarity.Uncommon, 500, ShopItemType.MagicItemUncommon),
            (2, ItemRarity.Rare, 4000, ShopItemType.MagicItemRare),
            (3, ItemRarity.VeryRare, 15000, ShopItemType.MagicItemVeryRare)
        ];

        foreach (var (bonus, rarity, gold, shop) in variants)
        {
            var feature = FeatureDefinitionBuilder
                .Create($"Feature{Name}Plus{bonus}")
                .SetGuiPresentation(Category.Feature)
                .AddToDB();

            feature.AddCustomSubFeatures(new ModifyWeaponAttackModeWraps(feature, bonus));

            var item = ItemDefinitionBuilder
                .Create(ItemDefinitions.GauntletsOfOgrePower, $"{Name}Plus{bonus}")
                .SetGuiPresentation(Category.Item, Sprites.GetSprite(Name, Resources.WrapsOfUnarmedPower, 128))
                .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
                .SetItemRarity(rarity)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .NoAttunement()
                .SetGold(gold)
                .SetStaticProperties(BuildFrom(feature, false), BuildFrom(actionAffinityToggle, false))
                .AddToDB();

            item.inDungeonEditor = Main.Settings.AddNewWeaponsAndRecipesToEditor;
            MerchantContext.AddItem(item, shop);
        }
    }

    private sealed class ModifyWeaponAttackModeWraps(FeatureDefinition feature, int bonus) : IModifyWeaponAttackMode
    {
        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem weapon,
            bool canAddAbilityDamageBonus)
        {
            if (!ValidatorsWeapon.IsUnarmed(attackMode))
            {
                return;
            }

            attackMode.ToHitBonus += bonus;
            attackMode.ToHitBonusTrends.Add(
                new TrendInfo(bonus, FeatureSourceType.CharacterFeature, feature.Name, feature));

            var damage = attackMode.EffectDescription.FindFirstDamageForm();

            if (damage == null)
            {
                return;
            }

            damage.BonusDamage += bonus;
            damage.DamageBonusTrends.Add(
                new TrendInfo(bonus, FeatureSourceType.CharacterFeature, feature.Name, feature));

            // toggle: on = Force damage, off = the strike's normal damage type
            if (character.IsToggleEnabled((ActionDefinitions.Id)ExtraActionId.WrapsOfUnarmedPowerToggle))
            {
                damage.DamageType = DamageTypeForce;
            }
        }
    }
}
