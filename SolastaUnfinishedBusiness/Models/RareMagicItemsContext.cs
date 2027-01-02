using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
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

// Stormwalker's Cloak, Sword of Life Stealing, Sword of Wounding, Wand of Binding, Wings of Flying, Prismatic Rune,
// Flame Tongue, Life-Sapping Blade and Mage Breaker
internal static class RareMagicItemsContext
{
    private const string StormwalkersCloakName = "StormwalkersCloak";
    private const string LifeStealingName = "SwordOfLifeStealing";
    private const string WoundingName = "SwordOfWounding";
    private const string WandOfBindingName = "WandOfBinding";
    private const string WingsName = "WingsOfFlying";
    private const string RuneName = "PrismaticRune";
    private const string FlameTongueName = "FlameTongue";
    private const string LifeSappingName = "LifeSappingBlade";
    private const string MageBreakerName = "MageBreaker";

    private const int CloakSaveDc = 13;
    private const int WandSaveDc = 17;
    private const int WoundingSaveDc = 15;
    private const int HellishRebukeRange = 12; // 60 ft

    // the weapon types of the game that match the source text (there is no Glaive in Solasta)
    private static readonly (string name, ItemDefinition definition)[] Swords =
    [
        ("Shortsword", ItemDefinitions.Shortsword),
        ("Scimitar", ItemDefinitions.Scimitar),
        ("Rapier", ItemDefinitions.Rapier),
        ("Longsword", ItemDefinitions.Longsword),
        ("Greatsword", ItemDefinitions.Greatsword)
    ];

    private static readonly (string name, ItemDefinition definition)[] MeleeWeapons =
    [
        ("Dagger", ItemDefinitions.Dagger),
        ("Shortsword", ItemDefinitions.Shortsword),
        ("Scimitar", ItemDefinitions.Scimitar),
        ("Rapier", ItemDefinitions.Rapier),
        ("Longsword", ItemDefinitions.Longsword),
        ("Greatsword", ItemDefinitions.Greatsword),
        ("Handaxe", ItemDefinitions.Handaxe),
        ("Battleaxe", ItemDefinitions.Battleaxe),
        ("Greataxe", ItemDefinitions.Greataxe),
        ("Mace", ItemDefinitions.Mace),
        ("Morningstar", ItemDefinitions.Morningstar),
        ("Warhammer", ItemDefinitions.Warhammer),
        ("Maul", ItemDefinitions.Maul),
        ("Spear", ItemDefinitions.Spear)
    ];

    private static readonly (string name, ItemDefinition definition)[] FinesseWeapons =
    [
        ("Dagger", ItemDefinitions.Dagger),
        ("Shortsword", ItemDefinitions.Shortsword),
        ("Scimitar", ItemDefinitions.Scimitar),
        ("Rapier", ItemDefinitions.Rapier)
    ];

    private static readonly (string name, string damageType)[] RuneTypes =
    [
        ("Acid", DamageTypeAcid),
        ("Cold", DamageTypeCold),
        ("Fire", DamageTypeFire),
        ("Lightning", DamageTypeLightning),
        ("Thunder", DamageTypeThunder)
    ];

    // one charge per spell, however many creatures it affects
    private static readonly ConditionalWeakTable<RulesetEffect, object> RuneConvertedEffects = new();

    internal static readonly List<ItemDefinition> AllItems = [];

    internal static void Load()
    {
        BuildStormwalkersCloak();
        BuildSwordsOfLifeStealing();
        BuildSwordsOfWounding();
        BuildWandOfBinding();
        BuildWingsOfFlying();
        BuildPrismaticRune();
        BuildFlameTongues();
        BuildLifeSappingBlades();
        BuildMageBreaker();

        foreach (var item in AllItems)
        {
            item.inDungeonEditor = Main.Settings.AddNewWeaponsAndRecipesToEditor;
        }
    }

    private static void Register(ItemDefinition item)
    {
        AllItems.Add(item);
        MerchantContext.AddItem(item, ShopItemType.MagicItemRare);
    }

    private static bool IsItem(RulesetAttackMode attackMode, string prefix)
    {
        return attackMode?.SourceDefinition is ItemDefinition { Name: var name } && name.StartsWith(prefix);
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

    private static DeviceFunctionDescription ChargeSpellFunction(SpellDefinition spell, int charges)
    {
        return new DeviceFunctionDescriptionBuilder()
            .SetUsage(
                EquipmentDefinitions.ItemUsage.Charges,
                DeviceFunctionDescription.FunctionUseAffinity.ChargeCost,
                charges)
            .SetSpell(spell)
            .Build();
    }

    #region Stormwalker's Cloak

    private static void BuildStormwalkersCloak()
    {
        var resistanceLightning = FeatureDefinitionDamageAffinityBuilder
            .Create(FeatureDefinitionDamageAffinitys.DamageAffinityLightningResistance,
                $"DamageAffinity{StormwalkersCloakName}Lightning")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var resistanceThunder = FeatureDefinitionDamageAffinityBuilder
            .Create(FeatureDefinitionDamageAffinitys.DamageAffinityThunderResistance,
                $"DamageAffinity{StormwalkersCloakName}Thunder")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        var functions = new List<DeviceFunctionDescription>();
        var properties = new List<ItemPropertyDescription>
        {
            BuildFrom(resistanceLightning, false), BuildFrom(resistanceThunder, false)
        };

        // Hellish Rebuke is a reaction spell; as a device function it is a plain action against one creature
        foreach (var (damageType, particle) in new[]
                 {
                     (DamageTypeLightning, SpellDefinitions.LightningBolt),
                     (DamageTypeThunder, SpellDefinitions.Thunderwave)
                 })
        {
            var typeName = damageType == DamageTypeLightning ? "Lightning" : "Thunder";

            var power = FeatureDefinitionPowerBuilder
                .Create($"Power{StormwalkersCloakName}HellishRebuke{typeName}")
                .SetGuiPresentation(Category.Feature, SpellDefinitions.HellishRebuke)
                .SetUsesFixed(ActivationTime.Action)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetTargetingData(Side.Enemy, RangeType.Distance, HellishRebukeRange,
                            TargetType.IndividualsUnique)
                        .SetSavingThrowData(
                            false,
                            AttributeDefinitions.Dexterity,
                            false,
                            EffectDifficultyClassComputation.FixedValue,
                            AttributeDefinitions.Dexterity,
                            CloakSaveDc)
                        .SetEffectForms(
                            EffectFormBuilder
                                .Create()
                                .SetDamageForm(damageType, 2, DieType.D10)
                                .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                                .Build())
                        .SetParticleEffectParameters(particle)
                        .Build())
                .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
                .AddToDB();

            functions.Add(ChargePowerFunction(power, 1));
        }

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.CloakOfProtection, StormwalkersCloakName)
            .SetGuiPresentation(Category.Item,
                Sprites.GetSprite(StormwalkersCloakName, Resources.StormwalkersCloak, 128))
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
                    // regains all expended charges at dawn
                    .SetRecharge(RechargeRate.Dawn, 3)
                    .SetOutOfChargesConsequence(EquipmentDefinitions.ItemOutOfCharges.Persist)
                    .SetSaveDc(CloakSaveDc)
                    .AddFunctions([.. functions])
                    .Build())
            .SetStaticProperties([.. properties])
            .AddToDB();

        Register(item);
    }

    #endregion

    #region Sword of Life Stealing

    private static void BuildSwordsOfLifeStealing()
    {
        var feature = FeatureDefinitionBuilder
            .Create($"Feature{LifeStealingName}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new PhysicalAttackFinishedByMeLifeStealing(feature));

        foreach (var (weaponName, weapon) in Swords)
        {
            var item = ItemDefinitionBuilder
                .Create(weapon, $"{LifeStealingName}{weaponName}")
                .SetGuiPresentation(Category.Item,
                    Sprites.GetSprite(LifeStealingName, Resources.SwordOfLifeStealing, 128))
                .SetItemRarity(ItemRarity.Rare)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .RequireAttunement()
                .SetGold(4000)
                .SetStaticProperties(BuildFrom(feature, false))
                .AddToDB();

            Register(item);
        }
    }

    // RAW a natural 20; here any critical hit (some features lower the critical threshold)
    private sealed class PhysicalAttackFinishedByMeLifeStealing(FeatureDefinition feature)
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

            if (rollOutcome != RollOutcome.CriticalSuccess ||
                !IsItem(attackMode, LifeStealingName) ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetDefender.CharacterFamily == CharacterFamilyDefinitions.Construct.Name ||
                rulesetDefender.CharacterFamily == CharacterFamilyDefinitions.Undead.Name)
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;
            var before = rulesetDefender.CurrentHitPoints + rulesetDefender.TemporaryHitPoints;
            var damageForm = new DamageForm
            {
                DamageType = DamageTypeNecrotic, DieType = DieType.D1, DiceNumber = 0, BonusDamage = 15
            };
            var applyFormsParams = new RulesetImplementationDefinitions.ApplyFormsParams
            {
                sourceCharacter = rulesetAttacker,
                targetCharacter = rulesetDefender,
                position = defender.LocationPosition
            };

            RulesetActor.InflictDamage(
                15,
                damageForm,
                DamageTypeNecrotic,
                applyFormsParams,
                rulesetDefender,
                false,
                rulesetAttacker.Guid,
                false,
                [],
                new RollInfo(DieType.D1, [], 15),
                false,
                out _);

            var damageTaken = before - (rulesetDefender.CurrentHitPoints + rulesetDefender.TemporaryHitPoints);

            rulesetAttacker.LogCharacterUsedFeature(feature);

            if (damageTaken > 0)
            {
                rulesetAttacker.ReceiveTemporaryHitPoints(
                    damageTaken, DurationType.UntilLongRest, 0, TurnOccurenceType.StartOfTurn, rulesetAttacker.Guid);
            }
        }
    }

    #endregion

    #region Sword of Wounding

    private static void BuildSwordsOfWounding()
    {
        var conditionWounded = ConditionDefinitionBuilder
            .Create($"Condition{WoundingName}Wounded")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBleeding)
            .SetConditionType(ConditionType.Detrimental)
            .SetSilent(Silent.None)
            .SetFeatures(FeatureDefinitionHealingModifiers.HealingModifierChilledByTouch)
            .AddToDB();

        // the save is repeated at the end of each of the target's turns
        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{WoundingName}")
            .SetGuiPresentation(Category.Feature)
            .SetNotificationTag(WoundingName)
            .SetDamageDice(DieType.D6, 2)
            .SetSpecificDamageType(DamageTypeNecrotic)
            .SetSavingThrowData(
                EffectDifficultyClassComputation.FixedValue,
                EffectSavingThrowType.None,
                AttributeDefinitions.Constitution,
                AttributeDefinitions.Constitution,
                WoundingSaveDc)
            .SetConditionOperations(
                new ConditionOperationDescription
                {
                    operation = ConditionOperationDescription.ConditionOperation.Add,
                    conditionDefinition = conditionWounded,
                    saveAffinity = EffectSavingThrowType.Negates,
                    canSaveToCancel = true,
                    saveOccurence = TurnOccurenceType.EndOfTurn,
                    hasSavingThrow = true
                })
            .AddToDB();

        // 1 hour
        conditionWounded.durationType = DurationType.Hour;
        conditionWounded.durationParameter = 1;

        foreach (var (weaponName, weapon) in Swords)
        {
            var item = ItemDefinitionBuilder
                .Create(weapon, $"{WoundingName}{weaponName}")
                .SetGuiPresentation(Category.Item, Sprites.GetSprite(WoundingName, Resources.SwordOfWounding, 128))
                .SetItemRarity(ItemRarity.Rare)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .RequireAttunement()
                .SetGold(4000)
                .SetStaticProperties(BuildFrom(additionalDamage, false))
                .AddToDB();

            Register(item);
        }
    }

    #endregion

    #region Wand of Binding

    private static void BuildWandOfBinding()
    {
        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.WandMagicMissile, WandOfBindingName)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(WandOfBindingName, Resources.WandOfBinding, 128))
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetGold(4000)
            .SetUsableDeviceDescription(
                new UsableDeviceDescriptionBuilder()
                    .SetUsage(EquipmentDefinitions.ItemUsage.Charges)
                    .SetChargesCapitalNumber(7)
                    // regains 1d6 + 1 expended charges daily at dawn
                    .SetRecharge(RechargeRate.Dawn, 1, DieType.D6, 1)
                    // if the last charge is expended, roll a d20: on a 1 the wand is destroyed
                    .SetOutOfChargesConsequence(EquipmentDefinitions.ItemOutOfCharges.DestroyOnRoll1)
                    .SetSaveDc(WandSaveDc)
                    .AddFunctions(
                        ChargeSpellFunction(SpellDefinitions.HoldMonster, 5),
                        ChargeSpellFunction(SpellDefinitions.HoldPerson, 2))
                    .Build())
            .AddToDB();

        Register(item);
    }

    #endregion

    #region Wings of Flying

    private static void BuildWingsOfFlying()
    {
        var conditionWings = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionFlying, $"Condition{WingsName}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionFlying)
            .SetPossessive()
            .SetFeatures(FeatureDefinitionMoveModes.MoveModeFly12)
            .AddToDB();

        conditionWings.ConditionTags.Clear();

        var powerWings = FeatureDefinitionPowerBuilder
            .Create($"Power{WingsName}")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerSorcererDraconicDragonWingsSprout)
            // RAW unusable for 1d12 hours after the wings disappear; here once per short rest
            .SetUsesFixed(ActivationTime.Action, RechargeRate.ShortRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionWings))
                    .SetParticleEffectParameters(FeatureDefinitionPowers.PowerSorcererDraconicDragonWingsSprout)
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(ValidatorsCharacter.HasNoneOfConditions(conditionWings.Name)))
            .AddToDB();

        var powerDismiss = FeatureDefinitionPowerBuilder
            .Create($"Power{WingsName}Dismiss")
            .SetGuiPresentation(Category.Feature,
                FeatureDefinitionPowers.PowerSorcererDraconicDragonWingsSprout)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(conditionWings, ConditionForm.ConditionOperation.Remove))
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(ValidatorsCharacter.HasAnyOfConditions(conditionWings.Name)))
            .AddToDB();

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.CloakOfProtection, WingsName)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(WingsName, Resources.WingsOfFlying, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetGold(4000)
            .SetStaticProperties(BuildFrom(powerWings, false), BuildFrom(powerDismiss, false))
            .AddToDB();

        Register(item);
    }

    #endregion

    #region Prismatic Rune

    private static void BuildPrismaticRune()
    {
        var chargesPower = FeatureDefinitionPowerBuilder
            .Create($"Power{RuneName}Charges")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var conditions = RuneTypes
            .Select(x => ConditionDefinitionBuilder
                .Create($"Condition{RuneName}{x.name}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
                .SetSilent(Silent.None)
                .AddToDB())
            .ToArray();

        var conditionNames = conditions.Select(x => x.Name).ToArray();
        var properties = new List<ItemPropertyDescription> { BuildFrom(chargesPower, false) };
        // the element choices are functions of the rune, so they show when the item is used
        var elementFunctions = new List<DeviceFunctionDescription>();

        for (var i = 0; i < RuneTypes.Length; i++)
        {
            var forms = new List<EffectForm>();

            for (var j = 0; j < RuneTypes.Length; j++)
            {
                forms.Add(EffectFormBuilder.ConditionForm(
                    conditions[j],
                    j == i ? ConditionForm.ConditionOperation.Add : ConditionForm.ConditionOperation.Remove));
            }

            // imbued until the next Long Rest, so it is chosen once per rest
            var power = FeatureDefinitionPowerBuilder
                .Create($"Power{RuneName}{RuneTypes[i].name}")
                .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerFunctionGoodberryHealingOther)
                .SetUsesFixed(ActivationTime.NoCost)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.UntilLongRest)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .SetEffectForms([.. forms])
                        .Build())
                .AddCustomSubFeatures(ValidatorsValidatePowerUse.HasNoneOfConditions(conditionNames))
                .AddToDB();

            elementFunctions.Add(new DeviceFunctionDescriptionBuilder()
                .SetUsage(useAffinity: DeviceFunctionDescription.FunctionUseAffinity.AtWill)
                .SetPower(power)
                .Build());
        }

        var featureRune = FeatureDefinitionBuilder
            .Create($"Feature{RuneName}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureRune.AddCustomSubFeatures(new MagicEffectBeforeHitConfirmedOnEnemyRune(featureRune, conditions));
        properties.Add(BuildFrom(featureRune, false));

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.AmuletOfHealth, RuneName)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(RuneName, Resources.PrismaticRune, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement(MagicItemsContext.SpellcasterClasses)
            .SetGold(4000)
            .SetUsableDeviceDescription(
                new UsableDeviceDescriptionBuilder()
                    .SetUsage(EquipmentDefinitions.ItemUsage.Charges)
                    .SetChargesCapitalNumber(6)
                    .SetRecharge(RechargeRate.Dawn, 1, DieType.D6)
                    .SetOutOfChargesConsequence(EquipmentDefinitions.ItemOutOfCharges.Persist)
                    .AddFunctions([ChargePowerFunction(chargesPower, 1), .. elementFunctions])
                    .Build())
            .SetStaticProperties([.. properties])
            .AddToDB();

        Register(item);
    }

    // RAW the wearer may spend 1 charge when casting a damage spell; here the charge is spent automatically while any
    // remain and the imbued type differs from the spell's own
    private sealed class MagicEffectBeforeHitConfirmedOnEnemyRune(
        FeatureDefinition feature,
        ConditionDefinition[] conditions) : IMagicEffectBeforeHitConfirmedOnEnemy
    {
        public IEnumerator OnMagicEffectBeforeHitConfirmedOnEnemy(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier actionModifier,
            RulesetEffect rulesetEffect,
            List<EffectForm> actualEffectForms,
            bool firstTarget,
            bool criticalHit)
        {
            var rulesetAttacker = attacker.RulesetCharacter;

            if (rulesetEffect is not RulesetEffectSpell)
            {
                yield break;
            }

            var chosen = -1;

            for (var i = 0; i < conditions.Length; i++)
            {
                if (!rulesetAttacker.HasConditionOfType(conditions[i].Name))
                {
                    continue;
                }

                chosen = i;

                break;
            }

            if (chosen < 0)
            {
                yield break;
            }

            var newDamageType = RuneTypes[chosen].damageType;
            var damageForms = actualEffectForms
                .Where(x => x.FormType == EffectForm.EffectFormType.Damage)
                .ToList();

            if (damageForms.Count == 0)
            {
                yield break;
            }

            if (!RuneConvertedEffects.TryGetValue(rulesetEffect, out _))
            {
                if (damageForms.All(x => x.DamageForm.DamageType == newDamageType))
                {
                    yield break;
                }

                var rune = rulesetAttacker.GetOriginalHero()?.CharacterInventory.InventorySlotsByName.Values
                    .Where(x => x.SlotTypeDefinition != SlotTypeDefinitions.ContainerSlot)
                    .Select(x => x.EquipedItem)
                    .OfType<RulesetItemDevice>()
                    .FirstOrDefault(x => x.ItemDefinition.Name == RuneName);

                if (rune == null || rune.RemainingCharges <= 0)
                {
                    yield break;
                }

                rune.SpendCharges(1);
                RuneConvertedEffects.Add(rulesetEffect, null);
                rulesetAttacker.LogCharacterUsedFeature(feature);
            }

            foreach (var effectForm in damageForms)
            {
                effectForm.DamageForm.damageType = newDamageType;
            }
        }
    }

    #endregion

    #region Flame Tongue

    private static void BuildFlameTongues()
    {
        var conditionAblaze = ConditionDefinitionBuilder
            .Create($"Condition{FlameTongueName}Ablaze")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHeroism)
            .SetSilent(Silent.None)
            .AddToDB();

        conditionAblaze.AddCustomSubFeatures(new OnItemEquippedFlameTongue(conditionAblaze));

        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{FlameTongueName}")
            .SetGuiPresentation(Category.Feature)
            .SetNotificationTag(FlameTongueName)
            .SetDamageDice(DieType.D6, 2)
            .SetSpecificDamageType(DamageTypeFire)
            .AddCustomSubFeatures(new ValidateDefinitionApplication(
                ValidatorsCharacter.HasAnyOfConditions(conditionAblaze.Name)))
            .AddToDB();

        var powerIgnite = FeatureDefinitionPowerBuilder
            .Create($"Power{FlameTongueName}Ignite")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.FlameBlade)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Permanent)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionAblaze))
                    .SetParticleEffectParameters(SpellDefinitions.FlameBlade)
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(ValidatorsCharacter.HasNoneOfConditions(conditionAblaze.Name)))
            .AddToDB();

        var powerExtinguish = FeatureDefinitionPowerBuilder
            .Create($"Power{FlameTongueName}Extinguish")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.FlameBlade)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(conditionAblaze, ConditionForm.ConditionOperation.Remove))
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(ValidatorsCharacter.HasAnyOfConditions(conditionAblaze.Name)))
            .AddToDB();

        foreach (var (weaponName, weapon) in MeleeWeapons)
        {
            var item = ItemDefinitionBuilder
                .Create(weapon, $"{FlameTongueName}{weaponName}")
                .SetGuiPresentation(Category.Item, Sprites.GetSprite(FlameTongueName, Resources.FlameTongue, 128))
                .SetItemRarity(ItemRarity.Rare)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .RequireAttunement()
                .SetGold(4000)
                .SetStaticProperties(
                    BuildFrom(additionalDamage, false),
                    BuildFrom(powerIgnite, false),
                    BuildFrom(powerExtinguish, false))
                .AddToDB();

            Register(item);
        }
    }

    // the flames die when the weapon is dropped, stowed or sheathed
    private sealed class OnItemEquippedFlameTongue(ConditionDefinition condition) : IOnItemEquipped
    {
        public void OnItemEquipped(RulesetCharacterHero hero)
        {
            var holding = new[] { EquipmentDefinitions.SlotTypeMainHand, EquipmentDefinitions.SlotTypeOffHand }
                .Select(slot => hero.CharacterInventory.InventorySlotsByName[slot].EquipedItem)
                .Any(item => item != null && item.ItemDefinition.Name.StartsWith(FlameTongueName));

            if (holding ||
                !hero.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, condition.Name, out var activeCondition))
            {
                return;
            }

            hero.RemoveCondition(activeCondition);
        }
    }

    #endregion

    #region Life-Sapping Blade

    private static void BuildLifeSappingBlades()
    {
        var conditionSapped = ConditionDefinitionBuilder
            .Create($"Condition{LifeSappingName}Sapped")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBleeding)
            .SetConditionType(ConditionType.Detrimental)
            .SetSilent(Silent.None)
            .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
            .SetFeatures(FeatureDefinitionHealingModifiers.HealingModifierChilledByTouch)
            .AddToDB();

        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{LifeSappingName}")
            .SetGuiPresentation(Category.Feature)
            .SetNotificationTag(LifeSappingName)
            .SetDamageDice(DieType.D4, 2)
            .SetSpecificDamageType(DamageTypeNecrotic)
            .AddConditionOperation(ConditionOperationDescription.ConditionOperation.Add, conditionSapped)
            .AddToDB();

        var powerDeath = FeatureDefinitionPowerBuilder
            .Create($"Power{LifeSappingName}Death")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.FingerOfDeath, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.Create().SetKillForm(KillCondition.Always).Build())
                    .SetParticleEffectParameters(SpellDefinitions.FingerOfDeath)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var featureDeath = FeatureDefinitionBuilder
            .Create($"Feature{LifeSappingName}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureDeath.AddCustomSubFeatures(new OnReducedToZeroHpByMeLifeSapping(powerDeath));

        foreach (var (weaponName, weapon) in FinesseWeapons)
        {
            var item = ItemDefinitionBuilder
                .Create(weapon, $"{LifeSappingName}{weaponName}")
                .SetGuiPresentation(Category.Item,
                    Sprites.GetSprite(LifeSappingName, Resources.LifeSappingBlade, 128))
                .SetItemRarity(ItemRarity.Rare)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .RequireAttunement()
                .SetGold(4000)
                .SetStaticProperties(
                    WeaponPlus1,
                    BuildFrom(additionalDamage, false),
                    BuildFrom(featureDeath, false),
                    BuildFrom(powerDeath, false))
                .AddToDB();

            Register(item);
        }
    }

    private sealed class OnReducedToZeroHpByMeLifeSapping(FeatureDefinitionPower powerDeath)
        : IOnReducedToZeroHpByMe
    {
        public IEnumerator HandleReducedToZeroHpByMe(
            GameLocationCharacter attacker,
            GameLocationCharacter downedCreature,
            RulesetAttackMode attackMode,
            RulesetEffect activeEffect)
        {
            if (!IsItem(attackMode, LifeSappingName) ||
                downedCreature.RulesetCharacter is not { IsDead: false })
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerDeath, attacker.RulesetCharacter);

            attacker.MyExecuteActionSpendPower(usablePower, downedCreature);
        }
    }

    #endregion

    #region Mage Breaker

    private static void BuildMageBreaker()
    {
        var magicAffinity = FeatureDefinitionMagicAffinityBuilder
            .Create($"MagicAffinity{MageBreakerName}")
            .SetGuiPresentation(Category.Feature)
            .SetConcentrationModifiers(ConcentrationAffinity.Disadvantage)
            .AddToDB();

        var conditionBroken = ConditionDefinitionBuilder
            .Create($"Condition{MageBreakerName}Broken")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDazzled)
            .SetConditionType(ConditionType.Detrimental)
            .SetSilent(Silent.None)
            .SetFeatures(magicAffinity)
            .AddToDB();

        var feature = FeatureDefinitionBuilder
            .Create($"Feature{MageBreakerName}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new PhysicalAttackBeforeHitConfirmedOnEnemyMageBreaker(conditionBroken));

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.Dagger, MageBreakerName)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(MageBreakerName, Resources.MageBreaker, 128))
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .NoAttunement()
            .SetGold(4000)
            .SetStaticProperties(WeaponPlus1, BuildFrom(feature, false))
            .AddToDB();

        Register(item);
    }

    // the condition lasts until the end of the attacker's turn, so the damage of this hit and of any other attack
    // made this turn forces the concentration save with Disadvantage
    private sealed class PhysicalAttackBeforeHitConfirmedOnEnemyMageBreaker(ConditionDefinition condition)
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
            var rulesetDefender = defender.RulesetCharacter;
            var rulesetAttacker = attacker.RulesetCharacter;

            if (!IsItem(attackMode, MageBreakerName) ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetDefender.ConcentratedSpell == null)
            {
                yield break;
            }

            rulesetDefender.InflictCondition(
                condition.Name,
                DurationType.Round,
                1,
                TurnOccurenceType.EndOfSourceTurn,
                AttributeDefinitions.TagEffect,
                rulesetAttacker.Guid,
                rulesetAttacker.CurrentFaction.Name,
                1,
                condition.Name,
                0,
                0,
                0);
        }
    }

    #endregion
}
