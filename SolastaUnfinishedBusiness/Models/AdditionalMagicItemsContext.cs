using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterClassDefinitions;
using static SolastaUnfinishedBusiness.Models.ItemPropertyDescriptionsContext;

namespace SolastaUnfinishedBusiness.Models;

// Amulet of the Devout, Dragon's Wrath Weapon, Vicious Weapon, Weapon of Warning, Far Realm Shard and Holy Avenger
internal static class AdditionalMagicItemsContext
{
    private const string DragonsWrathPrefix = "DragonsWrathWeapon";
    private const int TentacleRange = 6; // 30 ft

    // "any weapon" is approximated with this list of common weapons
    private static readonly (string name, ItemDefinition definition)[] Weapons =
    [
        ("Dagger", ItemDefinitions.Dagger),
        ("Shortsword", ItemDefinitions.Shortsword),
        ("Longsword", ItemDefinitions.Longsword),
        ("Rapier", ItemDefinitions.Rapier),
        ("Greatsword", ItemDefinitions.Greatsword),
        ("Longbow", ItemDefinitions.Longbow)
    ];

    // Holy Avenger is limited to a short list of simple and martial weapons (name, +3 base weapon)
    private static readonly (string name, ItemDefinition definition)[] HolyAvengerWeapons =
    [
        ("Longsword", GetDefinition<ItemDefinition>("Longsword+3")),
        ("Greatsword", GetDefinition<ItemDefinition>("Greatsword+3")),
        ("Battleaxe", ItemDefinitions.BattleaxePlus3),
        ("Mace", GetDefinition<ItemDefinition>("Mace+3")),
        ("Warhammer", GetDefinition<ItemDefinition>("Warhammer+3"))
    ];

    private static readonly (string name, string damageType, SpellDefinition particle)[] BreathTypes =
    [
        ("Acid", DamageTypeAcid, SpellDefinitions.AcidSplash),
        ("Cold", DamageTypeCold, SpellDefinitions.ConeOfCold),
        ("Fire", DamageTypeFire, SpellDefinitions.BurningHands),
        ("Lightning", DamageTypeLightning, SpellDefinitions.LightningBolt),
        ("Poison", DamageTypePoison, SpellDefinitions.PoisonSpray)
    ];

    // name, rarity, bonus, extra dice, gold, cone length (cells), save DC, cone dice
    private static readonly (string name, ItemRarity rarity, int bonus, int dice, int gold, int cone, int dc, int
        coneDice)[] DragonTiers =
        [
            ("Slumbering", ItemRarity.Uncommon, 0, 0, 400, 0, 0, 0),
            ("Stirring", ItemRarity.Rare, 1, 1, 4000, 0, 0, 0),
            ("Wakened", ItemRarity.VeryRare, 2, 2, 40000, 6, 16, 8),
            ("Ascendant", ItemRarity.Legendary, 3, 3, 200000, 12, 18, 12)
        ];

    internal static readonly List<ItemDefinition> AllItems = [];

    internal static void Load()
    {
        BuildAmuletsOfTheDevout();
        BuildViciousWeapons();
        BuildWeaponsOfWarning();
        BuildDragonsWrathWeapons();
        BuildFarRealmShard();
        BuildHolyAvengers();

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

    private static ShopItemType ToShopItemType(ItemRarity rarity)
    {
        return rarity switch
        {
            ItemRarity.Uncommon => ShopItemType.MagicItemUncommon,
            ItemRarity.Rare => ShopItemType.MagicItemRare,
            ItemRarity.VeryRare => ShopItemType.MagicItemVeryRare,
            _ => ShopItemType.MagicItemLegendary
        };
    }

    #region Amulet of the Devout

    private static void BuildAmuletsOfTheDevout()
    {
        const string NAME = "AmuletOfTheDevout";

        var powerFreeChannelDivinity = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}FreeChannelDivinity")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.Dawn)
            .SetShowCasting(false)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var featureFreeChannelDivinity = FeatureDefinitionBuilder
            .Create($"Feature{NAME}FreeChannelDivinity")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureFreeChannelDivinity.AddCustomSubFeatures(
            new PowerOrSpellFinishedByMeAmuletOfTheDevout(featureFreeChannelDivinity, powerFreeChannelDivinity));

        (ItemRarity rarity, int bonus, int gold)[] tiers =
            [(ItemRarity.Uncommon, 1, 400), (ItemRarity.Rare, 2, 4000), (ItemRarity.VeryRare, 3, 40000)];

        foreach (var (rarity, bonus, gold) in tiers)
        {
            var name = $"{NAME}Plus{bonus}";

            var magicAffinity = FeatureDefinitionMagicAffinityBuilder
                .Create($"MagicAffinity{name}")
                .SetGuiPresentation(Category.Feature)
                .SetCastingModifiers(bonus, SpellParamsModifierType.FlatValue, bonus)
                .AddToDB();

            var item = ItemDefinitionBuilder
                .Create(ItemDefinitions.HolySymbolAmulet, name)
                .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.AmuletOfTheDevout, 128))
                .SetItemRarity(rarity)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .RequireAttunement(Cleric, Paladin)
                .SetGold(gold)
                .SetStaticProperties(
                    BuildFrom(magicAffinity, false),
                    BuildFrom(featureFreeChannelDivinity, false),
                    BuildFrom(powerFreeChannelDivinity, false))
                .AddToDB();

            Register(item, ToShopItemType(rarity));
        }
    }

    // once per dawn the first Channel Divinity use is refunded
    // this must be a character level hook (IMagicEffectFinishedByMe on the item's feature): IPowerOrSpellFinishedByMe is
    // only read from the power being used, so it never fired for powers such as Abjure Foes or Turn Undead
    private sealed class PowerOrSpellFinishedByMeAmuletOfTheDevout(
        FeatureDefinition feature,
        FeatureDefinitionPower powerTracker)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action is not CharacterActionMagicEffect { Countered: false, ExecutionFailed: false } ||
                action.ActionParams.RulesetEffect is not RulesetEffectPower
                {
                    PowerDefinition: { RechargeRate: RechargeRate.ChannelDivinity } power
                })
            {
                yield break;
            }

            var rulesetCharacter = attacker.RulesetCharacter;
            var usableTracker = PowerProvider.Get(powerTracker, rulesetCharacter);

            if (rulesetCharacter.GetRemainingUsesOfPower(usableTracker) <= 0 ||
                rulesetCharacter.UsedChannelDivinity <= 0)
            {
                yield break;
            }

            rulesetCharacter.UsePower(usableTracker);
            rulesetCharacter.UsedChannelDivinity = System.Math.Max(0, rulesetCharacter.UsedChannelDivinity - power.CostPerUse);
            rulesetCharacter.LogCharacterUsedFeature(feature);
        }
    }

    #endregion

    #region Vicious Weapon

    private static void BuildViciousWeapons()
    {
        const string NAME = "ViciousWeapon";

        foreach (var (weaponName, weapon) in CustomWeaponsContext.WithAllMartialWeapons(Weapons))
        {
            // the extra 2d6 is a second damage form on the weapon itself, so it is applied on every hit and is shown
            // on the weapon's damage line (e.g. 1d8 + 2d6); it uses the same damage type as the weapon's normal damage
            var damageType = weapon.WeaponDescription.EffectDescription.FindFirstDamageForm().DamageType;

            var item = ItemDefinitionBuilder
                .Create(weapon, $"{NAME}{weaponName}")
                .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.ViciousWeapon, 128))
                .SetItemRarity(ItemRarity.Rare)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .SetGold(4000)
                .SetWeaponDescription(new WeaponDescription(weapon.WeaponDescription))
                .AddToDB();

            // make sure the copy keeps the tags (Thrown, Ammunition...) and ranges of the weapon
            item.WeaponDescription.weaponTags = [.. weapon.WeaponDescription.WeaponTags];
            item.WeaponDescription.reachRange = weapon.WeaponDescription.reachRange;
            item.WeaponDescription.closeRange = weapon.WeaponDescription.closeRange;
            item.WeaponDescription.maxRange = weapon.WeaponDescription.maxRange;

            item.WeaponDescription.EffectDescription.effectForms.Add(
                EffectFormBuilder
                    .Create()
                    .SetDamageForm(damageType, 2, DieType.D6)
                    .SetCreatedBy(false, false)
                    .Build());

            Register(item, ShopItemType.MagicItemRare);
        }
    }

    #endregion

    #region Weapon of Warning

    private static void BuildWeaponsOfWarning()
    {
        const string NAME = "WeaponOfWarning";

        // RAW also the allies within 30 feet; here only the wielder rolls Initiative with Advantage
        var combatAffinity = FeatureDefinitionCombatAffinityBuilder
            .Create($"CombatAffinity{NAME}")
            .SetGuiPresentation(Category.Feature)
            .SetInitiativeAffinity(AdvantageType.Advantage)
            .AddToDB();

        foreach (var (weaponName, weapon) in CustomWeaponsContext.WithAllMartialWeapons(Weapons))
        {
            var item = ItemDefinitionBuilder
                .Create(weapon, $"{NAME}{weaponName}")
                .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.WeaponOfWarning, 128))
                .SetItemRarity(ItemRarity.Uncommon)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .RequireAttunement()
                .SetGold(400)
                .SetStaticProperties(BuildFrom(combatAffinity, false))
                .AddToDB();

            Register(item, ShopItemType.MagicItemUncommon);
        }
    }

    #endregion

    #region Dragon's Wrath Weapon

    private static void BuildDragonsWrathWeapons()
    {
        foreach (var (typeName, damageType, particle) in BreathTypes)
        {
            var featureSplash = FeatureDefinitionBuilder
                .Create($"FeatureDragonsWrathWeaponSplash{typeName}")
                .SetGuiPresentation("FeatureDragonsWrathWeaponSlumbering", Category.Feature)
                .AddToDB();

            featureSplash.AddCustomSubFeatures(new PhysicalAttackFinishedByMeDragonsWrath(damageType));

            foreach (var (tierName, rarity, bonus, dice, gold, cone, dc, coneDice) in DragonTiers)
            {
                var name = $"{DragonsWrathPrefix}{tierName}{typeName}";
                var properties = new List<ItemPropertyDescription> { BuildFrom(featureSplash, false) };

                if (bonus > 0)
                {
                    properties.Add(bonus switch { 1 => WeaponPlus1, 2 => WeaponPlus2, _ => WeaponPlus3 });

                    var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
                        .Create($"AdditionalDamage{name}")
                        .SetGuiPresentationNoContent(true)
                        .SetNotificationTag(DragonsWrathPrefix)
                        .SetDamageDice(DieType.D6, dice)
                        .SetSpecificDamageType(damageType)
                        .AddToDB();

                    properties.Add(BuildFrom(additionalDamage, false));
                }

                if (cone > 0)
                {
                    properties.Add(BuildFrom(BuildBreath($"Power{name}Breath", tierName, damageType, particle,
                        cone, dc, coneDice), false));
                }

                var item = ItemDefinitionBuilder
                    .Create(ItemDefinitions.Longsword, name)
                    .SetGuiPresentation(Category.Item,
                        Sprites.GetSprite(DragonsWrathPrefix, Resources.DragonsWrathWeapon, 128))
                    .SetItemRarity(rarity)
                    .MakeMagical()
                    .SetRequiresIdentification(false)
                    .RequireAttunement()
                    .SetGold(gold)
                    .SetStaticProperties(properties)
                    .AddToDB();

                Register(item, ToShopItemType(rarity));
            }
        }
    }

    private static FeatureDefinitionPower BuildBreath(
        string name,
        string tierName,
        string damageType,
        SpellDefinition particle,
        int coneLength,
        int saveDc,
        int diceNumber)
    {
        return FeatureDefinitionPowerBuilder
            .Create(name)
            .SetGuiPresentation($"PowerDragonsWrathWeapon{tierName}Breath", Category.Feature, particle)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.Dawn)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Cone, coneLength)
                    .ExcludeCaster()
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Dexterity,
                        false,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Dexterity,
                        saveDc)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(damageType, diceNumber, DieType.D6)
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .Build())
                    .SetParticleEffectParameters(particle)
                    .Build())
            .AddToDB();
    }

    // Slumbering: on a natural 20 each enemy within 5 feet of the target takes 5 damage of the breath type
    private sealed class PhysicalAttackFinishedByMeDragonsWrath(string damageType) : IPhysicalAttackFinishedByMe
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
            if (rollOutcome != RollOutcome.CriticalSuccess ||
                attackMode?.SourceDefinition is not ItemDefinition { Name: var itemName } ||
                !itemName.StartsWith(DragonsWrathPrefix))
            {
                yield break;
            }

            var targets = ServiceRepository.GetService<IGameLocationCharacterService>().ValidCharacters
                .Where(x =>
                    x != defender &&
                    x.IsOppositeSide(attacker.Side) &&
                    x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                    defender.IsWithinRange(x, 1))
                .ToList();

            foreach (var target in targets)
            {
                var damageForm = new DamageForm
                {
                    DamageType = damageType, DieType = DieType.D1, DiceNumber = 0, BonusDamage = 5
                };
                var applyFormsParams = new RulesetImplementationDefinitions.ApplyFormsParams
                {
                    sourceCharacter = attacker.RulesetCharacter,
                    targetCharacter = target.RulesetCharacter,
                    position = target.LocationPosition
                };

                RulesetActor.InflictDamage(
                    5,
                    damageForm,
                    damageType,
                    applyFormsParams,
                    target.RulesetCharacter,
                    false,
                    attacker.RulesetCharacter.Guid,
                    false,
                    [],
                    new RollInfo(DieType.D1, [], 5),
                    false,
                    out _);
            }
        }
    }

    #endregion

    #region Far Realm Shard

    private static void BuildFarRealmShard()
    {
        const string NAME = "FarRealmShard";

        var conditionFrightened = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionFrightened, $"Condition{NAME}Frightened")
            .SetParentCondition(ConditionDefinitions.ConditionFrightened)
            .SetSpecialDuration(DurationType.Round, 0, TurnOccurenceType.StartOfTurn)
            .AddToDB();

        var powerTentacle = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Tentacle")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Fear, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, TentacleRange, TargetType.IndividualsUnique)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Charisma,
                        false,
                        EffectDifficultyClassComputation.SpellCastingFeature,
                        AttributeDefinitions.Charisma)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypePsychic, 3, DieType.D6)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionFrightened, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.Fear)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var featureTentacle = FeatureDefinitionBuilder
            .Create($"Feature{NAME}Tentacle")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureTentacle.AddCustomSubFeatures(new MagicEffectFinishedByMeFarRealmShard(powerTentacle));

        // a spellcasting focus for sorcerers, held in a hand like the Orb of Sorcery
        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.ArcaneFocusOrb, NAME)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.FarRealmShard, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement(Sorcerer)
            // held in a hand, or carried in the utility slot where the component pouch goes
            .SetSlotTypes(
                SlotTypeDefinitions.MainHandSlot, SlotTypeDefinitions.OffHandSlot,
                GetDefinition<SlotTypeDefinition>("UtilitySlot"), SlotTypeDefinitions.ContainerSlot)
            .SetSlotsWhereActive(
                SlotTypeDefinitions.MainHandSlot, SlotTypeDefinitions.OffHandSlot,
                GetDefinition<SlotTypeDefinition>("UtilitySlot"))
            .SetGold(4000)
            .SetStaticProperties(
                BuildFrom(featureTentacle, false),
                BuildFrom(powerTentacle, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemRare);
    }

    // when a spell is cast with Metamagic a tentacle strikes a creature, the spell's first enemy target or else
    // the nearest enemy within 30 feet
    private sealed class MagicEffectFinishedByMeFarRealmShard(FeatureDefinitionPower powerTentacle)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action is not CharacterActionCastSpell { Countered: false, ExecutionFailed: false } actionCastSpell ||
                actionCastSpell.ActiveSpell.MetamagicOption == null)
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;
            var target = targets
                .Where(x => x.IsOppositeSide(attacker.Side) &&
                            x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                            attacker.IsWithinRange(x, TentacleRange))
                .FirstOrDefault();

            target ??= ServiceRepository.GetService<IGameLocationCharacterService>().ValidCharacters
                .Where(x => x.IsOppositeSide(attacker.Side) &&
                            x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                            attacker.IsWithinRange(x, TentacleRange))
                .OrderBy(x => DistanceCalculation.GetDistanceFromCharacters(attacker, x))
                .FirstOrDefault();

            if (target == null)
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerTentacle, rulesetAttacker);

            attacker.MyExecuteActionSpendPower(usablePower, target);
        }
    }

    #endregion

    #region Holy Avenger

    private const string HolyAvengerName = "HolyAvenger";

    private static void BuildHolyAvengers()
    {
        var additionalDamageFiend = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{HolyAvengerName}Fiend")
            .SetGuiPresentationNoContent(true)
            .SetNotificationTag(HolyAvengerName)
            .SetDamageDice(DieType.D10, 2)
            .SetSpecificDamageType(DamageTypeRadiant)
            .SetTriggerCondition(AdditionalDamageTriggerCondition.SpecificCharacterFamily)
            .SetRequiredCharacterFamily(CharacterFamilyDefinitions.Fiend)
            .AddToDB();

        var additionalDamageUndead = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{HolyAvengerName}Undead")
            .SetGuiPresentationNoContent(true)
            .SetNotificationTag(HolyAvengerName)
            .SetDamageDice(DieType.D10, 2)
            .SetSpecificDamageType(DamageTypeRadiant)
            .SetTriggerCondition(AdditionalDamageTriggerCondition.SpecificCharacterFamily)
            .SetRequiredCharacterFamily(CharacterFamilyDefinitions.Undead)
            .AddToDB();

        // the aura itself is resolved in OnHolyAvengerSavingThrow; this feature only describes it on the item
        var featureAura = FeatureDefinitionBuilder
            .Create($"Feature{HolyAvengerName}Aura")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        foreach (var (weaponName, weapon) in HolyAvengerWeapons)
        {
            var item = ItemDefinitionBuilder
                .Create(weapon, $"{HolyAvengerName}{weaponName}")
                .SetGuiPresentation(Category.Item, Sprites.GetSprite(HolyAvengerName, Resources.HolyAvenger, 128))
                .SetItemRarity(ItemRarity.Legendary)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .RequireAttunement(Paladin)
                .SetGold(200000)
                .SetStaticProperties(
                    WeaponPlus3,
                    BuildFrom(additionalDamageFiend, false),
                    BuildFrom(additionalDamageUndead, false),
                    BuildFrom(featureAura, false))
                .AddToDB();

            HolyAvengers.Add(item);
            Register(item, ShopItemType.MagicItemLegendary);
        }
    }

    private static readonly List<ItemDefinition> HolyAvengers = [];

    // PATCH: while a Paladin holds a Holy Avenger, they and friendly creatures within 10 feet
    // (30 feet at Paladin level 17 or higher) have Advantage on saving throws against spells
    internal static void OnHolyAvengerSavingThrow(
        RulesetActor target, BaseDefinition sourceDefinition, List<TrendInfo> advantageTrends)
    {
        if (HolyAvengers.Count == 0 ||
            sourceDefinition is not SpellDefinition ||
            GameLocationCharacter.GetFromActor(target) is not { } gameLocationTarget)
        {
            return;
        }

        foreach (var gameLocationCharacter in ServiceRepository.GetService<IGameLocationCharacterService>()
                     .ValidCharacters)
        {
            if (gameLocationCharacter.Side != gameLocationTarget.Side ||
                gameLocationCharacter.RulesetCharacter.GetOriginalHero() is not { } hero)
            {
                continue;
            }

            var holyAvenger = new[] { EquipmentDefinitions.SlotTypeMainHand, EquipmentDefinitions.SlotTypeOffHand }
                .Select(slot => hero.CharacterInventory.InventorySlotsByName[slot].EquipedItem)
                .FirstOrDefault(item => item != null && HolyAvengers.Contains(item.ItemDefinition));

            if (holyAvenger == null)
            {
                continue;
            }

            // 10 feet = 2 cells, 30 feet = 6 cells
            var range = hero.GetClassLevel(Paladin) >= 17 ? 6 : 2;

            if (gameLocationCharacter != gameLocationTarget &&
                !gameLocationCharacter.IsWithinRange(gameLocationTarget, range))
            {
                continue;
            }

            advantageTrends.Add(new TrendInfo(1, FeatureSourceType.Equipment, holyAvenger.ItemDefinition.Name,
                holyAvenger.ItemDefinition));

            return;
        }
    }

    #endregion
}
