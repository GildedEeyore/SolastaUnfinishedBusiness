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
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using TA;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Models.CombatMagicItemsContext;
using static SolastaUnfinishedBusiness.Models.ItemPropertyDescriptionsContext;

namespace SolastaUnfinishedBusiness.Models;

// Rope of Entanglement, Ring of the Ram, Giant Slayer, Dragon Slayer, Arrow-Catching Shield, Walloping Ammunition,
// Spell-Refueling Ring, Boots of the Winding Path, Blood Amulet, Potion of Dragon's Breath and
// Martialist's Quarterstaff
internal static class ExtraMagicItemsContext
{
    private const string RopeOfEntanglementName = "RopeOfEntanglement";
    private const string RingOfTheRamName = "RingOfTheRam";
    private const string GiantSlayerName = "GiantSlayer";
    private const string DragonSlayerName = "DragonSlayer";
    private const string ArrowCatchingShieldName = "ArrowCatchingShield";
    private const string WallopingAmmunitionName = "WallopingAmmunition";
    internal const string SpellRefuelingRingName = "SpellRefuelingRing";
    private const string BootsOfTheWindingPathName = "BootsOfTheWindingPath";
    private const string BloodAmuletName = "BloodAmulet";
    private const string PotionOfDragonsBreathName = "PotionOfDragonsBreath";
    private const string MartialistsQuarterstaffName = "MartialistsQuarterstaff";

    private const int Range20 = 4; // 20 ft
    private const int Range30 = 6; // 30 ft
    private const int Range60 = 12; // 60 ft

    // the same weapon types every other magic weapon of the mod is made for
    private static readonly (string name, ItemDefinition definition)[] SlayerWeaponTypes =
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

    internal static readonly List<ItemDefinition> AllItems = [];

    internal static void Load()
    {
        BuildRopeOfEntanglement();
        BuildRingOfTheRam();
        BuildSlayerWeapons(GiantSlayerName, CharacterFamilyDefinitions.Giant, 2, true);
        BuildSlayerWeapons(DragonSlayerName, CharacterFamilyDefinitions.Dragon, 3, false);
        BuildArrowCatchingShield();
        BuildWallopingAmmunition();
        BuildSpellRefuelingRing();
        BuildBootsOfTheWindingPath();
        BuildBloodAmulet();
        BuildPotionsOfDragonsBreath();
        BuildMartialistsQuarterstaff();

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

    private static DeviceFunctionDescription AtWillPowerFunction(FeatureDefinitionPower power)
    {
        return new DeviceFunctionDescriptionBuilder()
            .SetUsage(useAffinity: DeviceFunctionDescription.FunctionUseAffinity.AtWill)
            .SetPower(power)
            .Build();
    }

    #region Rope of Entanglement

    private static void BuildRopeOfEntanglement()
    {
        const string NAME = RopeOfEntanglementName;
        const int DC = 15;

        var conditionRestrained = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionRestrained, $"Condition{NAME}Restrained")
            .SetParentCondition(ConditionDefinitions.ConditionRestrained)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionRestrained)
            .AddToDB();

        // RAW the target stays restrained until you let go of the rope; here it lasts up to 1 hour or until released
        var powerEntangle = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Entangle)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, Range20, TargetType.IndividualsUnique)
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
                            .SetConditionForm(conditionRestrained, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.Entangle)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        // repeating the command as a Bonus Action coils the rope back up and frees the target
        var powerRelease = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Release")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.FreedomOfMovement)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Distance, Range30, TargetType.IndividualsUnique)
                    .ExcludeCaster()
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(conditionRestrained,
                            ConditionForm.ConditionOperation.Remove))
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.WandMagicMissile, NAME)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.RopeOfEntanglement, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .NoAttunement()
            .SetGold(4000)
            .SetUsableDeviceDescription(
                new UsableDeviceDescriptionBuilder()
                    .SetSaveDc(DC)
                    .AddFunctions(AtWillPowerFunction(powerEntangle), AtWillPowerFunction(powerRelease))
                    .Build())
            .AddToDB();

        Register(item, ShopItemType.MagicItemRare);
    }

    #endregion

    #region Ring of the Ram

    private static void BuildRingOfTheRam()
    {
        const string NAME = RingOfTheRamName;

        var functions = new List<DeviceFunctionDescription>();

        // each charge spent: 2d10 Force damage and the target is pushed 5 feet away from you
        for (var charges = 1; charges <= 3; charges++)
        {
            var power = FeatureDefinitionPowerBuilder
                .Create($"Power{NAME}{charges}")
                .SetGuiPresentation(Category.Feature, SpellDefinitions.MagicMissile)
                .SetUsesFixed(ActivationTime.Action)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetTargetingData(Side.Enemy, RangeType.Distance, Range60, TargetType.IndividualsUnique)
                        .SetEffectForms(
                            EffectFormBuilder
                                .Create()
                                .SetDamageForm(DamageTypeForce, charges * 2, DieType.D10)
                                .Build(),
                            EffectFormBuilder
                                .Create()
                                .SetMotionForm(MotionForm.MotionType.PushFromOrigin, charges)
                                .Build())
                        .SetParticleEffectParameters(SpellDefinitions.MagicMissile)
                        .Build())
                .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
                .AddToDB();

            functions.Add(ChargePowerFunction(power, charges));
        }

        var item = ItemDefinitionBuilder
            .Create(GetDefinition<ItemDefinition>("RingOfColdResistance"), NAME)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.RingOfTheRam, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetGold(4000)
            .SetStaticProperties(new List<ItemPropertyDescription>())
            .SetUsableDeviceDescription(
                new UsableDeviceDescriptionBuilder()
                    .SetUsage(EquipmentDefinitions.ItemUsage.Charges)
                    .SetChargesCapitalNumber(3)
                    // regains 1d3 expended charges daily at dawn
                    .SetRecharge(RechargeRate.Dawn, 1, DieType.D3)
                    .SetOutOfChargesConsequence(EquipmentDefinitions.ItemOutOfCharges.Persist)
                    .SetMagicAttackBonus(7)
                    .AddFunctions([.. functions])
                    .Build())
            .AddToDB();

        Register(item, ShopItemType.MagicItemRare);
    }

    #endregion

    #region Giant Slayer and Dragon Slayer

    private static void BuildSlayerWeapons(
        string name,
        CharacterFamilyDefinition family,
        int extraDice,
        bool knocksProne)
    {
        // the extra damage is of the weapon's type
        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{name}")
            .SetGuiPresentationNoContent(true)
            .SetNotificationTag(name)
            .SetDamageDice(DieType.D6, extraDice)
            .SetTriggerCondition(AdditionalDamageTriggerCondition.SpecificCharacterFamily)
            .SetRequiredCharacterFamily(family)
            .AddToDB();

        additionalDamage.additionalDamageType = AdditionalDamageType.SameAsBaseDamage;

        var properties = new List<ItemPropertyDescription> { WeaponPlus1, BuildFrom(additionalDamage, false) };

        if (knocksProne)
        {
            var powerProne = FeatureDefinitionPowerBuilder
                .Create($"Power{name}")
                .SetGuiPresentation(Category.Feature, SpellDefinitions.Earthquake, hidden: true)
                .SetUsesFixed(ActivationTime.NoCost)
                .SetShowCasting(false)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetTargetingData(Side.All, RangeType.Distance, Range60, TargetType.IndividualsUnique)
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
                        .SetParticleEffectParameters(SpellDefinitions.Earthquake)
                        .Build())
                .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
                .AddToDB();

            var featureProne = FeatureDefinitionBuilder
                .Create($"Feature{name}")
                .SetGuiPresentation(Category.Feature)
                .AddToDB();

            featureProne.AddCustomSubFeatures(new PhysicalAttackFinishedByMeGiantSlayer(family, powerProne));
            properties.Add(BuildFrom(featureProne, false));
            properties.Add(BuildFrom(powerProne, false));
        }

        foreach (var (weaponName, weapon) in CustomWeaponsContext.WithAllMartialWeapons(SlayerWeaponTypes))
        {
            var item = ItemDefinitionBuilder
                .Create(weapon, $"{name}{weaponName}")
                .SetGuiPresentation(Category.Item, Sprites.GetSprite(name, GetSlayerIcon(name), 128))
                .SetItemRarity(ItemRarity.Rare)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .NoAttunement()
                .SetGold(4000)
                .SetStaticProperties(properties)
                .AddToDB();

            Register(item, ShopItemType.MagicItemRare);
        }
    }

    private static byte[] GetSlayerIcon(string name)
    {
        return name == GiantSlayerName ? Resources.GiantSlayer : Resources.DragonSlayer;
    }

    // a Giant hit by the weapon makes a DC 15 Strength saving throw or has the Prone condition
    private sealed class PhysicalAttackFinishedByMeGiantSlayer(
        CharacterFamilyDefinition family,
        FeatureDefinitionPower power) : IPhysicalAttackFinishedByMe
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
                attackMode is not { SourceDefinition: ItemDefinition { Name: var itemName } } ||
                !itemName.StartsWith(GiantSlayerName) ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetDefender.CharacterFamily != family.Name)
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(power, attacker.RulesetCharacter);

            attacker.MyExecuteActionSpendPower(usablePower, defender);
        }
    }

    #endregion

    #region Arrow-Catching Shield

    private static void BuildArrowCatchingShield()
    {
        const string NAME = ArrowCatchingShieldName;

        var feature = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new ArrowCatchingBehavior(feature));

        // RAW the +2 bonus is in addition to the shield's own bonus, so it is built on the plain Shield
        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.Shield, NAME)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.ArrowCatchingShield, 128))
            .SetItemRarity(ItemRarity.Rare)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetGold(4000)
            .SetStaticProperties(BuildFrom(feature, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemRare);
    }

    private sealed class ArrowCatchingBehavior(FeatureDefinition feature)
        : IPhysicalAttackInitiatedOnMe, IPhysicalAttackRedirectOnMeOrAlly
    {
        private const string ReactionType = "ArrowCatchingShield";

        // +2 bonus to Armor Class against ranged attack rolls, applied as a -2 penalty on the attack roll
        public IEnumerator OnPhysicalAttackInitiatedOnMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier attackModifier,
            RulesetAttackMode attackMode)
        {
            if (attackModifier.Proximity == AttackProximity.Range &&
                IsWielding(defender.RulesetCharacter, ArrowCatchingShieldName))
            {
                attackModifier.AttackRollModifier -= 2;
                attackModifier.AttacktoHitTrends.Add(
                    new TrendInfo(-2, FeatureSourceType.Equipment, feature.Name, feature));
            }

            yield break;
        }

        // Reaction: become the target of a ranged attack made against a target within 5 feet of you
        public IEnumerator OnPhysicalAttackRedirectOnMeOrAlly(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            RulesetAttackMode attackMode)
        {
            if (helper == defender ||
                helper.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                !IsWielding(helper.RulesetCharacter, ArrowCatchingShieldName) ||
                !attacker.IsOppositeSide(helper.Side) ||
                helper.Side != defender.Side ||
                !helper.IsWithinRange(defender, 1) ||
                !helper.CanReact() ||
                !helper.CanPerceiveTarget(attacker))
            {
                yield break;
            }

            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                helper,
                ReactionType,
                $"CustomReaction{ReactionType}Description".Formatted(Category.Reaction, attacker.Name,
                    defender.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                helper.SpendActionType(ActionDefinitions.ActionType.Reaction);
                helper.RulesetCharacter.LogCharacterUsedFeature(feature);
                action.ActionParams.TargetCharacters[0] = helper;
            }
        }
    }

    #endregion

    #region Walloping Ammunition

    private static void BuildWallopingAmmunition()
    {
        (string suffix, string ammoName, string poisonedName)[] types =
        [
            ("Arrow", "Arrow", "Arrow_Poisoned_BasicPoison"),
            ("Bolt", "Bolt", "Bolt_Poisoned_ArivadsKiss")
        ];

        foreach (var (suffix, ammoName, poisonedName) in types)
        {
            var name = $"{WallopingAmmunitionName}{suffix}";
            var baseItem = GetDefinition<ItemDefinition>(ammoName);
            var effectSource = GetDefinition<ItemDefinition>(poisonedName);

            var item = ItemDefinitionBuilder
                .Create(baseItem, name)
                .SetGuiPresentation(Category.Item,
                    Sprites.GetSprite(WallopingAmmunitionName, Resources.WallopingAmmunition, 128))
                .SetItemRarity(ItemRarity.Common)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .SetGold(50)
                .AddToDB();

            // a creature hit by this ammunition makes a DC 10 Strength saving throw or has the Prone condition
            item.ammunitionDefinition = new AmmunitionDescription(baseItem.AmmunitionDescription)
            {
                effectDescription = EffectDescriptionBuilder
                    .Create(effectSource.AmmunitionDescription.EffectDescription)
                    .SetSavingThrowData(
                        false,
                        AttributeDefinitions.Strength,
                        false,
                        EffectDifficultyClassComputation.FixedValue,
                        AttributeDefinitions.Strength,
                        10)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(ConditionDefinitions.ConditionProne,
                                ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .Build()
            };

            Register(item, ShopItemType.MagicItemCommon);
        }
    }

    #endregion

    #region Spell-Refueling Ring

    private static void BuildSpellRefuelingRing()
    {
        const string NAME = SpellRefuelingRingName;

        // once until the next dawn, recover one expended spell slot of level 3 or lower as a Bonus Action
        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerWizardArcaneRecovery)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.Dawn)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetParticleEffectParameters(SpellDefinitions.Heal)
                    .Build())
            .AddCustomSubFeatures(new PowerOrSpellFinishedByMeSpellRefuelingRing())
            .AddToDB();

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.RingFeatherFalling, NAME)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.SpellRefuelingRing, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Uncommon)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement(MagicItemsContext.SpellcasterClasses)
            .SetGold(2000)
            .SetStaticProperties(BuildFrom(power, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemUncommon);
    }

    private sealed class PowerOrSpellFinishedByMeSpellRefuelingRing : IPowerOrSpellFinishedByMe
    {
        private const int MaxSlotLevel = 3;

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var rulesetCaster = action.ActingCharacter.RulesetCharacter;
            var hero = rulesetCaster.GetOriginalHero();

            if (hero == null)
            {
                yield break;
            }

            var repertoire = hero.SpellRepertoires.FirstOrDefault(x =>
                Enumerable.Range(1, MaxSlotLevel)
                    .Any(level => x.usedSpellsSlots.TryGetValue(level, out var used) && used > 0));

            if (repertoire == null)
            {
                yield break;
            }

            // player controlled heroes pick the slot on the same screen Arcane Recovery uses; the screen is limited
            // to one slot of level 3 or lower by the SlotRecoveryModal patch
            if (ServiceRepository.GetService<IPlayerControllerService>()?.ActivePlayerController
                    ?.IsCharacterControlled(hero) == true)
            {
                Gui.GuiService.GetScreen<SlotRecoveryModal>().ShowSlotRecovery(
                    hero, SpellRefuelingRingName, repertoire, MaxSlotLevel, MaxSlotLevel);

                yield break;
            }

            // otherwise the highest expended slot is recovered
            var recoveredLevel = Enumerable.Range(1, MaxSlotLevel)
                .Reverse()
                .FirstOrDefault(x => repertoire.usedSpellsSlots.TryGetValue(x, out var used) && used > 0);

            if (recoveredLevel == 0)
            {
                yield break;
            }

            repertoire.usedSpellsSlots[recoveredLevel]--;
            repertoire.RepertoireRefreshed?.Invoke(repertoire);
            rulesetCaster.LogCharacterActivatesAbility(
                "Item/&SpellRefuelingRingTitle",
                "Feedback/&RecoverSpellSlotOfLevel",
                extra: [(ConsoleStyleDuplet.ParameterType.Positive, recoveredLevel.ToString())]);
        }
    }

    #endregion

    #region Boots of the Winding Path

    private static void BuildBootsOfTheWindingPath()
    {
        const string NAME = BootsOfTheWindingPathName;

        var tracker = new WindingPathTracker();

        // teleport up to 15 feet to an unoccupied space you can see that you occupied during the current turn
        var power = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.MistyStep)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, 3, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.TeleportToDestination)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.MistyStep)
                    .Build())
            .AddCustomSubFeatures(tracker)
            .AddToDB();

        var feature = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(tracker);

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.BootsOfElvenKind, NAME)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.BootsOfTheWindingPath, 128))
            .SetMerchantCategory(MerchantCategoryDefinitions.MagicDevice)
            .SetItemRarity(ItemRarity.Uncommon)
            .MakeMagical()
            .SetRequiresIdentification(false)
            .RequireAttunement()
            .SetGold(2000)
            .SetStaticProperties(BuildFrom(feature, false), BuildFrom(power, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemUncommon);
    }

    // remembers the spaces the wearer occupied since the start of its turn
    private sealed class WindingPathTracker
        : IMoveStepStarted, ICharacterTurnStartListener, IFilterTargetingPosition
    {
        private const int MaxRemembered = 256;

        private static readonly Dictionary<ulong, HashSet<int3>> Occupied = new();

        public void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
        {
            Occupied[locationCharacter.Guid] = [locationCharacter.LocationPosition];
        }

        public void MoveStepStarted(GameLocationCharacter mover, int3 source, int3 destination)
        {
            if (!Occupied.TryGetValue(mover.Guid, out var positions))
            {
                positions = [];
                Occupied[mover.Guid] = positions;
            }

            if (positions.Count >= MaxRemembered)
            {
                positions.Clear();
            }

            positions.Add(source);
            positions.Add(destination);
        }

        public IEnumerator ComputeValidPositions(CursorLocationSelectPosition cursorLocationSelectPosition)
        {
            var character = cursorLocationSelectPosition.ActionParams?.ActingCharacter;

            if (character == null ||
                !Occupied.TryGetValue(character.Guid, out var positions))
            {
                yield break;
            }

            var positioningService = ServiceRepository.GetService<IGameLocationPositioningService>();
            var visibilityService = ServiceRepository.GetService<IGameLocationVisibilityService>();
            var maxDistance = (int)cursorLocationSelectPosition.maxDistance;

            foreach (var position in positions.ToArray())
            {
                if (position == character.LocationPosition ||
                    int3.Distance(cursorLocationSelectPosition.centerPosition, position) > maxDistance ||
                    !positioningService.CanPlaceCharacter(character, position, CellHelpers.PlacementMode.Station) ||
                    !positioningService.CanCharacterStayAtPosition_Floor(
                        character, position, onlyCheckCellsWithRealGround: true) ||
                    !visibilityService.MyIsCellPerceivedByCharacter(position, character,
                        additionalBlockedLightingState: LocationDefinitions.LightingState.Darkness,
                        requireLineOfSight: cursorLocationSelectPosition.requiresVisibilityForPosition))
                {
                    continue;
                }

                cursorLocationSelectPosition.validPositionsCache.Add(position);
            }
        }
    }

    #endregion

    #region Blood Amulet

    private static void BuildBloodAmulet()
    {
        const string NAME = BloodAmuletName;
        const int DC = 15;

        var powerCharges = BuildChargesPower(NAME);

        var powerExhaust = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Effect")
            .SetGuiPresentation(Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, Range60, TargetType.IndividualsUnique)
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
                            .SetConditionForm(ConditionDefinitions.ConditionExhausted,
                                ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetImpactEffectParameters(SpellDefinitions.RayOfEnfeeblement)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var feature = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        feature.AddCustomSubFeatures(new BloodAmuletBehavior(feature, powerExhaust));

        var item = ItemDefinitionBuilder
            .Create(ItemDefinitions.AmuletOfHealth, NAME)
            .SetGuiPresentation(Category.Item, Sprites.GetSprite(NAME, Resources.BloodAmulet, 128))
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
                    // regains 1d3 expended charges daily at dawn
                    .SetRecharge(RechargeRate.Dawn, 1, DieType.D3)
                    .SetOutOfChargesConsequence(EquipmentDefinitions.ItemOutOfCharges.Persist)
                    .AddFunctions(ChargePowerFunction(powerCharges, 1))
                    .Build())
            .SetStaticProperties(BuildFrom(feature, false), BuildFrom(powerCharges, false))
            .AddToDB();

        Register(item, ShopItemType.MagicItemRare);
    }

    // whenever you deal damage to a creature, you can expend 1 charge to deal an extra 2d10 Necrotic damage and force
    // it to make a DC 15 Constitution saving throw, gaining 1 level of Exhaustion on a failed save
    private sealed class BloodAmuletBehavior(FeatureDefinition feature, FeatureDefinitionPower powerExhaust)
        : IPhysicalAttackBeforeHitConfirmedOnEnemy, IPhysicalAttackFinishedByMe,
            IMagicEffectBeforeHitConfirmedOnEnemy, IMagicEffectFinishedByMe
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
            yield return Offer(battleManager, attacker, defender, actualEffectForms);
        }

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
            // only effects that deal damage
            if (actualEffectForms.All(x => x.FormType != EffectForm.EffectFormType.Damage))
            {
                yield break;
            }

            yield return Offer(battleManager, attacker, defender, actualEffectForms);
        }

        private IEnumerator Offer(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            List<EffectForm> actualEffectForms)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var amulet = GetHeldDevice(rulesetAttacker, BloodAmuletName);

            if (amulet == null || amulet.RemainingCharges <= 0)
            {
                yield break;
            }

            var selected = -1;

            yield return attacker.MyReactToSelectOption(
                attacker,
                BloodAmuletName,
                $"CustomReaction{BloodAmuletName}Description".Formatted(Category.Reaction, defender.Name),
                [(Gui.Localize($"Reaction/&CustomReaction{BloodAmuletName}Drain"), true)],
                option => selected = option,
                0,
                battleManager);

            if (selected < 0)
            {
                yield break;
            }

            amulet.SpendCharges(1);
            rulesetAttacker.LogCharacterUsedFeature(feature);
            _targets.Add(defender);

            // part of the hit, so a critical hit doubles these dice too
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

            var usablePower = PowerProvider.Get(powerExhaust, attacker.RulesetCharacter);

            attacker.MyExecuteActionSpendPower(usablePower, defender);
        }

        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            foreach (var target in targets.Where(x => _targets.Remove(x)))
            {
                if (target.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false })
                {
                    continue;
                }

                var usablePower = PowerProvider.Get(powerExhaust, attacker.RulesetCharacter);

                attacker.MyExecuteActionSpendPower(usablePower, target);
            }

            yield break;
        }
    }

    #endregion

    #region Potion of Dragon's Breath

    private static void BuildPotionsOfDragonsBreath()
    {
        const string NAME = PotionOfDragonsBreathName;
        const int DC = 13;

        // the potion is the color of the chromatic dragon that provided the scale
        (string color, string damageType)[] colors =
        [
            ("Black", DamageTypeAcid),
            ("Blue", DamageTypeLightning),
            ("Green", DamageTypePoison),
            ("Red", DamageTypeFire),
            ("White", DamageTypeCold)
        ];

        var dragonbornPowers = DatabaseRepository.GetDatabase<FeatureDefinitionPower>()
            .Where(x => x.Name.StartsWith("PowerDragonbornBreathWeapon"))
            .ToArray();

        foreach (var (color, damageType) in colors)
        {
            var name = $"{NAME}{color}";
            var dragonbornPower = dragonbornPowers.First(
                x => x.EffectDescription.FindFirstDamageFormOfType([damageType]) != null);

            // the 3d6 breath of the 2nd level spell, exhaled as an Action while the potion lasts
            var powerBreath = FeatureDefinitionPowerBuilder
                .Create($"Power{name}Breath")
                .SetGuiPresentation(Category.Feature, dragonbornPower.GuiPresentation.SpriteReference)
                .SetUsesFixed(ActivationTime.Action)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetTargetingData(Side.All, RangeType.Self, 1, TargetType.Cone, 3)
                        .SetEffectAdvancement(EffectIncrementMethod.None)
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
                                .SetDamageForm(damageType, 3, DieType.D6)
                                .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                                .Build())
                        .SetCasterEffectParameters(dragonbornPower)
                        .SetImpactEffectParameters(dragonbornPower)
                        .SetParticleEffectParameters(dragonbornPower)
                        .SetAnimationMagicEffect(dragonbornPower.EffectDescription.AnimationMagicEffect)
                        .Build())
                .AddToDB();

            var conditionBreath = ConditionDefinitionBuilder
                .Create($"Condition{name}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHeroism)
                .SetPossessive()
                .SetConditionType(ConditionType.Beneficial)
                .AddFeatures(powerBreath)
                .SetConditionParticleReference(dragonbornPower)
                .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
                .AddToDB();

            var powerDrink = FeatureDefinitionPowerBuilder
                .Create($"Power{name}Drink")
                .SetGuiPresentation(Category.Feature, dragonbornPower.GuiPresentation.SpriteReference)
                .SetUsesFixed(ActivationTime.Action)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Minute, 1)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .SetEffectForms(EffectFormBuilder.ConditionForm(conditionBreath))
                        .SetParticleEffectParameters(SpellDefinitions.Heroism)
                        .Build())
                .SetUniqueInstance()
                .AddToDB();

            var item = ItemDefinitionBuilder
                .Create(ItemDefinitions.PotionOfHealing, name)
                .SetGuiPresentation(Category.Item,
                    Sprites.GetSprite(NAME, Resources.PotionOfDragonsBreath, 128))
                .SetItemRarity(ItemRarity.Uncommon)
                .MakeMagical()
                .SetRequiresIdentification(false)
                .SetFoodDescription(new FoodDescription { nutritiveCapacity = 0, perishable = true })
                .SetUsableDeviceDescription(powerDrink)
                .SetGold(150)
                .AddToDB();

            Register(item, ShopItemType.MagicItemUncommon);
        }
    }

    #endregion

    #region Martialist's Quarterstaff

    private static void BuildMartialistsQuarterstaff()
    {
        const string NAME = MartialistsQuarterstaffName;
        const int DC = 13;

        var powerCharges = BuildChargesPower(NAME);

        // Throw: until the end of your next turn the staff has the Thrown property (20/60) and returns to your hand
        var featureThrown = FeatureDefinitionBuilder
            .Create($"Feature{NAME}Thrown")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureThrown.AddCustomSubFeatures(
            new ReturningWeapon(IsMartialistsQuarterstaff),
            new ModifyWeaponAttackModeThrownMartialistsQuarterstaff());

        var conditionThrown = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Thrown")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHasted)
            .SetPossessive()
            .SetSilent(Silent.None)
            .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
            .SetFeatures(featureThrown)
            .AddToDB();

        var powerThrow = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Throw")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.MagicWeapon)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 2)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionThrown))
                    .SetParticleEffectParameters(SpellDefinitions.MagicWeapon)
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(ValidatorsCharacter.HasNoneOfConditions(conditionThrown.Name)),
                ModifyPowerVisibility.Hidden)
            .AddToDB();

        // Trip: the target makes a DC 13 Strength saving throw or has the Prone condition
        var powerProne = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Trip")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Earthquake, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.All, RangeType.Distance, 1, TargetType.IndividualsUnique)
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
                            .SetConditionForm(ConditionDefinitions.ConditionProne,
                                ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.Earthquake)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .AddToDB();

        var featureTrip = FeatureDefinitionBuilder
            .Create($"Feature{NAME}")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureTrip.AddCustomSubFeatures(new CustomBehaviorTripMartialistsQuarterstaff(featureTrip, powerProne));

        var item = MagicItemsContext.BuildStaff(NAME, ItemRarity.Uncommon, 2000,
            new UsableDeviceDescriptionBuilder()
                .SetUsage(EquipmentDefinitions.ItemUsage.Charges)
                .SetChargesCapitalNumber(4)
                // regains 1d4 expended charges daily at dawn
                .SetRecharge(RechargeRate.Dawn, 1, DieType.D4)
                .SetOutOfChargesConsequence(EquipmentDefinitions.ItemOutOfCharges.Persist)
                .SetSaveDc(DC)
                .AddFunctions(
                    ChargePowerFunction(powerCharges, 1),
                    ChargeSpellFunction(SpellsContext.SearingSmite, 2),
                    ChargePowerFunction(powerThrow, 1))
                .Build(),
            new MagicItemsContext.DeviceSpellLevels(),
            Resources.MartialistsQuarterstaff,
            [],
            BuildFrom(featureTrip, false),
            BuildFrom(powerCharges, false),
            BuildFrom(powerProne, false));

        Register(item, ShopItemType.MagicItemUncommon);
    }

    private static readonly IsWeaponValidHandler IsMartialistsQuarterstaff = (mode, _, _) =>
        mode?.SourceDefinition is ItemDefinition { Name: MartialistsQuarterstaffName };

    private sealed class ModifyWeaponAttackModeThrownMartialistsQuarterstaff : IModifyWeaponAttackMode
    {
        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem weapon,
            bool canAddAbilityDamageBonus)
        {
            if (!IsMartialistsQuarterstaff(attackMode, null, character))
            {
                return;
            }

            attackMode.AddAttackTagAsNeeded(TagsDefinitions.WeaponTagThrown);
            attackMode.thrown = true;
            attackMode.closeRange = 4;
            attackMode.maxRange = 12;
        }
    }

    // when you make a melee attack with the staff you can expend 1 charge to have Advantage on the attack roll; if the
    // attack hits, the target makes a DC 13 Strength saving throw or has the Prone condition
    private sealed class CustomBehaviorTripMartialistsQuarterstaff(
        FeatureDefinition feature,
        FeatureDefinitionPower powerProne)
        : IPhysicalAttackInitiatedByMe, IPhysicalAttackFinishedByMe
    {
        private readonly HashSet<GameLocationCharacter> _targets = [];

        public IEnumerator OnPhysicalAttackInitiatedByMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier attackModifier,
            RulesetAttackMode attackMode)
        {
            _targets.Remove(defender);

            if (!IsAttackWithItem(attackMode, MartialistsQuarterstaffName) ||
                !ValidatorsWeapon.IsMelee(attackMode))
            {
                yield break;
            }

            var rulesetAttacker = attacker.RulesetCharacter;
            var staff = GetHeldDevice(rulesetAttacker, MartialistsQuarterstaffName);

            if (staff == null || staff.RemainingCharges <= 0)
            {
                yield break;
            }

            var selected = -1;

            yield return attacker.MyReactToSelectOption(
                attacker,
                MartialistsQuarterstaffName,
                $"CustomReaction{MartialistsQuarterstaffName}Description".Formatted(Category.Reaction,
                    defender.Name),
                [(Gui.Localize($"Reaction/&CustomReaction{MartialistsQuarterstaffName}Trip"), true)],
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
            attackModifier.AttackAdvantageTrends.Add(
                new TrendInfo(1, FeatureSourceType.CharacterFeature, feature.Name, feature));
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
                rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                defender.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(powerProne, attacker.RulesetCharacter);

            attacker.MyExecuteActionSpendPower(usablePower, defender);
        }
    }

    #endregion
}
