using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Subclasses;

[UsedImplicitly]
public sealed class PsionMetamorph : AbstractSubclass
{
    private const string Name = "PsionMetamorph";

    private const string GrappledConditionName = "ConditionGrappleTarget";

    private static FeatureDefinitionAutoPreparedSpells _autoPreparedSpells;

    private static ConditionDefinition _conditionMutableForm;
    private static ConditionDefinition _conditionFleshWeaver;
    private static ConditionDefinition _conditionStride;
    private static ConditionDefinition _conditionFlexibility;
    private static ConditionDefinition _conditionMaulWeakened;
    private static ConditionDefinition _conditionLauncherUsed;
    private static ConditionDefinition _conditionLifeBendingUsed;

    private static readonly Dictionary<string, ConditionDefinition> StonyConditions = new();

    private static readonly List<ConditionDefinition> OrganicWeaponConditions = [];

    public PsionMetamorph()
    {
        // LEVEL 03

        _autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation("ExpandedSpells", Category.Feature)
            .SetAutoTag("Origin")
            .SetSpellcastingClass(PsionClass.Class)
            .AddPreparedSpellGroup(3, SpellDefinitions.CureWounds, SpellDefinitions.InflictWounds,
                SpellDefinitions.LesserRestoration)
            .AddPreparedSpellGroup(5, SpellDefinitions.Haste)
            .AddPreparedSpellGroup(7, SpellDefinitions.Stoneskin)
            .AddPreparedSpellGroup(9, SpellDefinitions.Contagion, SpellDefinitions.MassCureWounds)
            .AddToDB();

        // Mutable Form: Flesh Weaver (level 6) and Improved Mutable Form (level 10) are offered when it is used

        BuildConditions();

        var powerMutableForm = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"Power{Name}MutableForm")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PsionMutableForm", Resources.PsionMutableForm, 128))
            .SetSharedPool(ActivationTime.BonusAction, PsionClass.PowerPsionicEnergyDice)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(_conditionMutableForm))
                    .SetParticleEffectParameters(SpellDefinitions.Longstrider)
                    .Build())
            .AddToDB();

        powerMutableForm.AddCustomSubFeatures(
            new PowerOrSpellFinishedByMeMutableForm(),
            new ModifyEffectDescriptionImprovedMutableForm());

        // Organic Weapons

        var featureSetOrganicWeapons = BuildOrganicWeapons();

        // Flesh Weaver (level 6)

        var featureFleshWeaver = FeatureDefinitionBuilder
            .Create($"Feature{Name}FleshWeaver")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureFleshWeaver.AddCustomSubFeatures(new MagicEffectFinishedByMeEmpoweredHealing(featureFleshWeaver));

        // Extra Attack (level 6): cast a Psion cantrip in place of one of the attacks

        var featureExtraAttackCantrip = FeatureDefinitionBuilder
            .Create($"Feature{Name}ExtraAttackCantrip")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new AttackReplaceWithCantripPsion())
            .AddToDB();

        // Improved Mutable Form (level 10)

        var featureImprovedMutableForm = FeatureDefinitionBuilder
            .Create($"Feature{Name}ImprovedMutableForm")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        // Life-Bending Weapons (level 14)

        var featureLifeBendingWeapons = FeatureDefinitionBuilder
            .Create($"Feature{Name}LifeBendingWeapons")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureLifeBendingWeapons.AddCustomSubFeatures(
            new PhysicalAttackFinishedByMeLifeBendingWeapons(featureLifeBendingWeapons));

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.PsionMetamorph, 256))
            .AddFeaturesAtLevel(3, _autoPreparedSpells, powerMutableForm, featureSetOrganicWeapons)
            .AddFeaturesAtLevel(6,
                FeatureDefinitionAttributeModifiers.AttributeModifierFighterExtraAttack, featureExtraAttackCantrip,
                featureFleshWeaver)
            .AddFeaturesAtLevel(10, featureImprovedMutableForm)
            .AddFeaturesAtLevel(14, featureLifeBendingWeapons)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => PsionClass.Class;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice => PsionClass.SubclassChoice;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    internal static void LateLoad()
    {
        PsionClass.AddLateAutoPreparedSpells(
            _autoPreparedSpells, (3, "AlterSelf"), (5, "AuraOfVitality"), (7, "Polymorph"));
    }

    //
    // Mutable Form and its improvements
    //

    private static void BuildConditions()
    {
        _conditionMutableForm = ConditionDefinitionBuilder
            .Create($"Condition{Name}MutableForm")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionLongstrider)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create($"MovementAffinity{Name}MutableForm")
                    .SetGuiPresentationNoContent(true)
                    .SetBaseSpeedAdditiveModifier(1)
                    .AddToDB())
            .AddCustomSubFeatures(new ModifyWeaponAttackModeMutableForm(), new ModifyEffectDescriptionMutableFormTouch())
            .AddToDB();

        // Flesh Weaver: Organic Defense
        _conditionFleshWeaver = ConditionDefinitionBuilder
            .Create($"Condition{Name}FleshWeaver")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionAttributeModifierBuilder
                    .Create($"AttributeModifier{Name}FleshWeaver")
                    .SetGuiPresentationNoContent(true)
                    .SetModifier(FeatureDefinitionAttributeModifier.AttributeModifierOperation.Additive,
                        AttributeDefinitions.ArmorClass, 2)
                    .AddToDB())
            .AddToDB();

        // Stony Epidermis: advantage on concentration saves and resistance to one chosen damage type
        var concentration = FeatureDefinitionMagicAffinityBuilder
            .Create($"MagicAffinity{Name}StonyEpidermis")
            .SetGuiPresentationNoContent(true)
            .SetConcentrationModifiers(ConcentrationAffinity.Advantage)
            .AddToDB();

        StonyConditions.Add(string.Empty, ConditionDefinitionBuilder
            .Create($"Condition{Name}StonyEpidermis")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetFeatures(concentration)
            .AddToDB());

        foreach (var damageType in new[]
                 {
                     DamageTypeAcid, DamageTypeBludgeoning, DamageTypeCold, DamageTypeFire, DamageTypeLightning,
                     DamageTypePiercing, DamageTypePoison, DamageTypeSlashing, DamageTypeThunder
                 })
        {
            StonyConditions.Add(damageType, ConditionDefinitionBuilder
                .Create($"Condition{Name}StonyEpidermis{damageType.Replace("Damage", string.Empty)}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
                .SetPossessive()
                .SetFeatures(
                    FeatureDefinitionDamageAffinityBuilder
                        .Create($"DamageAffinity{Name}StonyEpidermis{damageType.Replace("Damage", string.Empty)}")
                        .SetGuiPresentationNoContent(true)
                        .SetDamageAffinityType(DamageAffinityType.Resistance)
                        .SetDamageType(damageType)
                        .AddToDB())
                .AddToDB());
        }

        // Superior Stride: Dash as a bonus action and a Climb Speed while not wearing armor
        _conditionStride = ConditionDefinitionBuilder
            .Create($"Condition{Name}SuperiorStride")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionActionAffinityBuilder
                    .Create($"ActionAffinity{Name}SuperiorStride")
                    .SetGuiPresentationNoContent(true)
                    .SetAuthorizedActions(ActionDefinitions.Id.DashBonus)
                    .AddToDB(),
                GetDefinition<FeatureDefinitionMoveMode>("MoveModeClimb6"))
            .AddToDB();

        // Unnatural Flexibility: +1 AC and spending 5 feet of movement to end the Grappled condition
        var powerSlipFree = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}UnnaturalFlexibilitySlipFree")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PsionUnnaturalFlexibility", Resources.PsionUnnaturalFlexibility, 128))
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(c =>
                    c.HasConditionOfType(GrappledConditionName) &&
                    ValidatorsCharacter.HasTacticalMovesAvailable(c)),
                new PowerOrSpellFinishedByMeSlipFree())
            .AddToDB();

        _conditionMaulWeakened = ConditionDefinitionBuilder
            .Create($"Condition{Name}FleshMaulWeakened")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDazzled)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionSavingThrowAffinityBuilder
                    .Create($"SavingThrowAffinity{Name}FleshMaulWeakened")
                    .SetGuiPresentationNoContent(true)
                    .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false,
                        AttributeDefinitions.Strength, AttributeDefinitions.Constitution)
                    .AddToDB())
            .AddToDB();

        _conditionLauncherUsed = ConditionDefinitionBuilder
            .Create($"Condition{Name}VisceraLauncherUsed")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        _conditionLifeBendingUsed = ConditionDefinitionBuilder
            .Create($"Condition{Name}LifeBendingUsed")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        _conditionFlexibility = ConditionDefinitionBuilder
            .Create($"Condition{Name}UnnaturalFlexibility")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionAttributeModifierBuilder
                    .Create($"AttributeModifier{Name}UnnaturalFlexibility")
                    .SetGuiPresentationNoContent(true)
                    .SetModifier(FeatureDefinitionAttributeModifier.AttributeModifierOperation.Additive,
                        AttributeDefinitions.ArmorClass, 1)
                    .AddToDB(),
                powerSlipFree)
            .AddToDB();
    }

    private static IEnumerable<ConditionDefinition> AllImprovedConditions()
    {
        return StonyConditions.Values
            .Concat([_conditionStride, _conditionFlexibility, _conditionFleshWeaver]);
    }

    private static void AddCondition(RulesetCharacter character, ConditionDefinition condition, int minutes)
    {
        character.AddConditionOfCategory(
            AttributeDefinitions.TagEffect,
            RulesetCondition.CreateActiveCondition(
                character.Guid,
                condition,
                DurationType.Minute,
                minutes,
                TurnOccurenceType.EndOfTurn,
                character.Guid,
                character.CurrentFaction.Name));
    }

    // a condition on a target that lasts one round, until the start of its next turn
    private static void AddCondition(
        RulesetCharacter target, ConditionDefinition condition, int rounds, RulesetCharacter source,
        TurnOccurenceType occurence)
    {
        target.AddConditionOfCategory(
            AttributeDefinitions.TagEffect,
            RulesetCondition.CreateActiveCondition(
                target.Guid,
                condition,
                DurationType.Round,
                rounds,
                occurence,
                source.Guid,
                source.CurrentFaction.Name));
    }

    private static IEnumerator Choose(
        GameLocationCharacter character, string descriptionKey, List<(string label, bool available)> options,
        System.Action<int> chosen)
    {
        yield return character.MyReactToSelectOption(
            character,
            "PsionicDiscipline",
            Gui.Localize(descriptionKey),
            options,
            chosen.Invoke);
    }

    // you roll the expended dice and gain Temporary Hit Points equal to the total plus your Intelligence modifier.
    // From level 6 you are asked whether to use Flesh Weaver, and from level 10 which Improved Mutable Form benefit
    private sealed class PowerOrSpellFinishedByMeMutableForm : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var actingCharacter = action.ActingCharacter;
            var rulesetCharacter = actingCharacter.RulesetCharacter;
            var level = rulesetCharacter.GetSubclassLevel(PsionClass.Class, Name);
            var minutes = level >= 10 ? 10 : 1;

            // a new use replaces the previous benefits
            rulesetCharacter.RemoveAllConditionsOfType(AllImprovedConditions().Select(x => x.Name).ToArray());

            var dice = 1;

            // Flesh Weaver: expend an additional Psionic Energy Die
            if (level >= 6 && rulesetCharacter.GetRemainingPowerUses(PsionClass.PowerPsionicEnergyDice) > 0)
            {
                var choice = 0;

                yield return Choose(
                    actingCharacter,
                    "Reaction/&CustomReactionMetamorphFleshWeaverDescription",
                    [
                        (Gui.Localize("Reaction/&CustomReactionMetamorphNo"), true),
                        (Gui.Localize("Reaction/&CustomReactionMetamorphYes"), true)
                    ],
                    option => choice = option);

                if (choice == 1)
                {
                    rulesetCharacter.UpdateUsageForPower(PsionClass.PowerPsionicEnergyDice, 1);
                    dice = 2;
                    AddCondition(rulesetCharacter, _conditionFleshWeaver, minutes);
                }
            }

            var roll = PsionClass.RollPsionicDice(rulesetCharacter, dice, baseDefinition.GuiPresentation.Title);

            rulesetCharacter.ReceiveTemporaryHitPoints(
                System.Math.Max(1, roll + PsionClass.GetIntModifier(rulesetCharacter)),
                DurationType.Minute, 1, TurnOccurenceType.EndOfTurn, rulesetCharacter.Guid);

            if (level < 10)
            {
                yield break;
            }

            // Improved Mutable Form: choose one benefit
            var noArmor = ValidatorsCharacter.HasNoArmor(rulesetCharacter);
            var benefit = 0;

            yield return Choose(
                actingCharacter,
                "Reaction/&CustomReactionMetamorphImprovedMutableFormDescription",
                [
                    (Gui.Localize("Condition/&ConditionPsionMetamorphStonyEpidermisTitle"), true),
                    (Gui.Localize("Condition/&ConditionPsionMetamorphSuperiorStrideTitle"), noArmor),
                    (Gui.Localize("Condition/&ConditionPsionMetamorphUnnaturalFlexibilityTitle"), true)
                ],
                option => benefit = option);

            switch (benefit)
            {
                case 0:
                    var types = StonyConditions.Keys.Where(x => x != string.Empty).ToList();
                    var type = 0;

                    yield return Choose(
                        actingCharacter,
                        "Reaction/&CustomReactionPsionicDisciplineStonyEpidermisDescription",
                        types.Select(x => (Gui.Localize($"Tooltip/&Tag{x}Title"), true)).ToList(),
                        option => type = option);

                    AddCondition(rulesetCharacter, StonyConditions[string.Empty], minutes);
                    AddCondition(rulesetCharacter, StonyConditions[types[type]], minutes);

                    break;
                case 1:
                    AddCondition(rulesetCharacter, _conditionStride, minutes);

                    break;
                default:
                    AddCondition(rulesetCharacter, _conditionFlexibility, minutes);

                    break;
            }
        }
    }

    // spend 5 feet of movement to end the Grappled condition
    private sealed class PowerOrSpellFinishedByMeSlipFree : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var actingCharacter = action.ActingCharacter;
            var rulesetCharacter = actingCharacter.RulesetCharacter;

            if (rulesetCharacter.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, GrappledConditionName, out var activeCondition))
            {
                rulesetCharacter.RemoveCondition(activeCondition);
                actingCharacter.UsedTacticalMoves += 1;
                actingCharacter.UsedTacticalMovesChanged?.Invoke(actingCharacter);
            }

            yield break;
        }
    }

    // the duration of Mutable Form becomes 10 minutes
    private sealed class ModifyEffectDescriptionImprovedMutableForm : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return character.GetSubclassLevel(PsionClass.Class, Name) >= 10;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            effectDescription.durationParameter = 10;

            return effectDescription;
        }
    }

    // your reach increases by 5 feet
    private sealed class ModifyWeaponAttackModeMutableForm : IModifyWeaponAttackMode
    {
        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem weapon,
            bool canAddAbilityDamageBonus)
        {
            if (attackMode is { Reach: true })
            {
                attackMode.reachRange += 1;
            }
        }
    }

    //
    // Organic Weapons
    //

    private enum OrganicWeapon
    {
        BoneBlade,
        FleshMaul,
        VisceraLauncher
    }

    private static UnityEngine.AddressableAssets.AssetReferenceSprite OrganicWeaponSprite(string weaponName)
    {
        return weaponName switch
        {
            "BoneBlade" => Sprites.GetSprite("PsionBoneBlade", Resources.PsionBoneBlade, 128),
            "FleshMaul" => Sprites.GetSprite("PsionFleshMaul", Resources.PsionFleshMaul, 128),
            _ => Sprites.GetSprite("PsionVisceraLauncher", Resources.PsionVisceraLauncher, 128)
        };
    }

    private static FeatureDefinitionFeatureSet BuildOrganicWeapons()
    {
        var powerOrganicWeapons = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}OrganicWeapons")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PsionFleshWeaver", Resources.PsionFleshWeaver, 128), hidden: true)
            .SetUsesFixed(ActivationTime.Action)
            .AddToDB();

        var subPowers = new List<FeatureDefinitionPower>();

        foreach (var weapon in new[] { OrganicWeapon.BoneBlade, OrganicWeapon.FleshMaul, OrganicWeapon.VisceraLauncher })
        {
            var condition = ConditionDefinitionBuilder
                .Create($"Condition{Name}{weapon}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
                .SetPossessive()
                .AddCustomSubFeatures(new ModifyWeaponAttackModeOrganicWeapon(weapon), new ModifyAttackActionModifierOrganicWeapon(weapon))
                .AddToDB();

            OrganicWeaponConditions.Add(condition);
        }

        // each weapon replaces the others, and all end when you are unconscious
        foreach (var condition in OrganicWeaponConditions)
        {
            condition.cancellingConditions.AddRange(
                OrganicWeaponConditions.Where(x => x != condition).Concat([GetDefinition<ConditionDefinition>("ConditionUnconscious")]));
        }

        foreach (var condition in OrganicWeaponConditions)
        {
            var weaponName = condition.Name.Substring($"Condition{Name}".Length);

            var subPower = FeatureDefinitionPowerBuilder
                .Create($"Power{Name}{weaponName}")
                .SetGuiPresentation(Category.Feature, OrganicWeaponSprite(weaponName), hidden: true)
                .SetUsesFixed(ActivationTime.Action)
                .SetShowCasting(false)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Permanent)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                        .Build())
                .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
                .AddToDB();

            subPowers.Add(subPower);
        }

        // return the limb to its previous form, no action required
        var subPowerRetract = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}OrganicWeaponsRetract")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PsionMutableForm", Resources.PsionMutableForm, 128), hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddCustomSubFeatures(
                ModifyPowerVisibility.Hidden,
                new ValidatorsValidatePowerUse(c =>
                    c.HasAnyConditionOfType(OrganicWeaponConditions.Select(x => x.Name).ToArray())),
                new PowerOrSpellFinishedByMeRetract())
            .AddToDB();

        subPowers.Add(subPowerRetract);

        PowerBundle.RegisterPowerBundle(powerOrganicWeapons, true, subPowers);

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}OrganicWeapons")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                powerOrganicWeapons,
                FeatureDefinitionBuilder
                    .Create($"Feature{Name}OrganicWeaponsEffects")
                    .SetGuiPresentationNoContent(true)
                    .AddCustomSubFeatures(new PhysicalAttackFinishedByMeOrganicWeapons())
                    .AddToDB())
            .AddToDB();
    }

    private sealed class PowerOrSpellFinishedByMeRetract : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            action.ActingCharacter.RulesetCharacter.RemoveAllConditionsOfType(
                OrganicWeaponConditions.Select(x => x.Name).ToArray());

            yield break;
        }
    }

    // your unarmed strike becomes the organic weapon and uses your Intelligence modifier
    private sealed class ModifyWeaponAttackModeOrganicWeapon(OrganicWeapon weapon) : IModifyWeaponAttackMode
    {
        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem item,
            bool canAddAbilityDamageBonus)
        {
            if (attackMode == null || !ValidatorsWeapon.IsUnarmed(attackMode))
            {
                return;
            }

            CanUseAttribute.ChangeAttackModeAttributeIfBetter(
                character, attackMode, attackMode.AbilityScore, AttributeDefinitions.Intelligence,
                canAddAbilityDamageBonus);

            var damage = attackMode.EffectDescription.FindFirstDamageForm();

            if (damage == null)
            {
                return;
            }

            damage.DiceNumber = 1;

            switch (weapon)
            {
                case OrganicWeapon.BoneBlade:
                    damage.DamageType = DamageTypePiercing;
                    damage.DieType = DieType.D8;

                    break;
                case OrganicWeapon.FleshMaul:
                    damage.DamageType = DamageTypeBludgeoning;
                    damage.DieType = DieType.D10;

                    break;
                default:
                    damage.DamageType = DamageTypeAcid;
                    damage.DieType = DieType.D6;
                    attackMode.Reach = false;
                    attackMode.Ranged = true;
                    attackMode.closeRange = 6;
                    attackMode.maxRange = 18;

                    break;
            }
        }
    }

    // Bone Blade: advantage if an ally who isn't incapacitated is within 5 feet of the target
    private sealed class ModifyAttackActionModifierOrganicWeapon(OrganicWeapon weapon) : IModifyAttackActionModifier
    {
        public void OnAttackComputeModifier(
            RulesetCharacter myself,
            RulesetCharacter defender,
            BattleDefinitions.AttackProximity attackProximity,
            RulesetAttackMode attackMode,
            string effectName,
            ref ActionModifier attackModifier)
        {
            if (weapon != OrganicWeapon.BoneBlade ||
                Gui.Battle == null ||
                attackMode == null ||
                !ValidatorsWeapon.IsUnarmed(attackMode))
            {
                return;
            }

            var attacker = GameLocationCharacter.GetFromActor(myself);
            var target = GameLocationCharacter.GetFromActor(defender);

            if (attacker == null || target == null)
            {
                return;
            }

            var allyNearby = Gui.Battle.AllContenders.Any(x =>
                x != attacker &&
                x != target &&
                x.Side == attacker.Side &&
                x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false, IsIncapacitated: false } &&
                target.IsWithinRange(x, 1));

            if (!allyNearby)
            {
                return;
            }

            var condition = OrganicWeaponConditions.First(x => x.Name == $"Condition{Name}{weapon}");

            attackModifier.AttackAdvantageTrends.Add(
                new TrendInfo(1, FeatureSourceType.Condition, condition.Name, condition));
        }
    }

    // Flesh Maul: the target has disadvantage on its next Strength or Constitution saving throw.
    // Viscera Launcher: once per turn, extra 1d6 acid damage
    private sealed class PhysicalAttackFinishedByMeOrganicWeapons : IPhysicalAttackFinishedByMe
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
            var rulesetDefender = defender.RulesetCharacter;

            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                attackMode == null ||
                !ValidatorsWeapon.IsUnarmed(attackMode) ||
                rulesetDefender is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            if (rulesetAttacker.HasConditionOfType($"Condition{Name}{OrganicWeapon.FleshMaul}"))
            {
                AddCondition(rulesetDefender, _conditionMaulWeakened, 1, rulesetAttacker, TurnOccurenceType.StartOfTurn);
            }
            else if (rulesetAttacker.HasConditionOfType($"Condition{Name}{OrganicWeapon.VisceraLauncher}") &&
                     !rulesetAttacker.HasConditionOfType(_conditionLauncherUsed.Name))
            {
                var roll = RollDie(DieType.D6, AdvantageType.None, out _, out _);

                rulesetAttacker.ShowDieRoll(DieType.D6, roll, title: Gui.Localize(
                    $"Condition/&Condition{Name}{OrganicWeapon.VisceraLauncher}Title"));
                PsionDisciplines.InflictDamage(attacker, defender, roll, DamageTypeAcid);

                AddRoundMarker(rulesetAttacker, _conditionLauncherUsed, TurnOccurenceType.EndOfTurn);
            }
        }
    }

    private static void AddRoundMarker(
        RulesetCharacter character, ConditionDefinition condition, TurnOccurenceType occurence)
    {
        character.AddConditionOfCategory(
            AttributeDefinitions.TagEffect,
            RulesetCondition.CreateActiveCondition(
                character.Guid,
                condition,
                DurationType.Round,
                1,
                occurence,
                character.Guid,
                character.CurrentFaction.Name));
    }

    // Life-Bending Weapons: roll one Psionic Energy Die (not expended) and deal that much extra Necrotic damage.
    // Alternatively expend the die, and allies within 30 feet regain Hit Points equal to the roll plus your
    // Intelligence modifier. This can be done once until the start of your next turn.
    private sealed class PhysicalAttackFinishedByMeLifeBendingWeapons(FeatureDefinition feature)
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

            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                attackMode == null ||
                !ValidatorsWeapon.IsUnarmed(attackMode) ||
                rulesetAttacker.GetSubclassLevel(PsionClass.Class, Name) < 14 ||
                !rulesetAttacker.HasAnyConditionOfType(OrganicWeaponConditions.Select(x => x.Name).ToArray()) ||
                defender.RulesetActor is not { IsDeadOrDyingOrUnconscious: false })
            {
                yield break;
            }

            var expend = false;

            if (rulesetAttacker.GetRemainingPowerUses(PsionClass.PowerPsionicEnergyDice) > 0 &&
                !rulesetAttacker.HasConditionOfType(_conditionLifeBendingUsed.Name))
            {
                var choice = 0;

                yield return Choose(
                    attacker,
                    "Reaction/&CustomReactionMetamorphLifeBendingDescription",
                    [
                        (Gui.Localize("Reaction/&CustomReactionMetamorphLifeBendingFree"), true),
                        (Gui.Localize("Reaction/&CustomReactionMetamorphLifeBendingExpend"), true)
                    ],
                    option => choice = option);

                expend = choice == 1;
            }

            if (expend)
            {
                rulesetAttacker.UpdateUsageForPower(PsionClass.PowerPsionicEnergyDice, 1);
                AddRoundMarker(rulesetAttacker, _conditionLifeBendingUsed, TurnOccurenceType.StartOfTurn);
            }

            var roll = PsionClass.RollPsionicDice(rulesetAttacker, 1, feature.GuiPresentation.Title);

            PsionDisciplines.InflictDamage(attacker, defender, roll, DamageTypeNecrotic);

            if (!expend || Gui.Battle == null)
            {
                yield break;
            }

            var healing = roll + PsionClass.GetIntModifier(rulesetAttacker);

            foreach (var ally in Gui.Battle
                         .GetContenders(attacker, isOppositeSide: false, withinRange: 6)
                         .Where(x => x.RulesetCharacter != null))
            {
                ally.RulesetCharacter.ReceiveHealing(System.Math.Max(1, healing), true, attacker.Guid);
            }
        }
    }

    // Empowered Healing: while Flesh Weaver is active, add a Psionic Energy Die roll to the Hit Points restored
    // by a spell cast with a spell slot
    private sealed class MagicEffectFinishedByMeEmpoweredHealing(FeatureDefinition feature) : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetAttacker = attacker.RulesetCharacter;

            if (action is not CharacterActionCastSpell { Countered: false, ExecutionFailed: false } actionCastSpell ||
                actionCastSpell.ActiveSpell.SpellDefinition.SpellLevel == 0 ||
                actionCastSpell.ActiveSpell.SlotLevel <= 0 ||
                !rulesetAttacker.HasConditionOfType(_conditionFleshWeaver.Name) ||
                targets.Count == 0 ||
                actionCastSpell.ActiveSpell.EffectDescription.EffectForms.All(
                    x => x.FormType != EffectForm.EffectFormType.Healing))
            {
                yield break;
            }

            var bonus = 0;

            yield return PsionClass.PromptPsionicDice(
                attacker,
                attacker,
                "CustomReactionMetamorphEmpoweredHealingDescription",
                1,
                count => bonus = PsionClass.RollPsionicDice(rulesetAttacker, count, feature.GuiPresentation.Title));

            if (bonus <= 0)
            {
                yield break;
            }

            foreach (var target in targets.Where(x => x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false }))
            {
                target.RulesetCharacter.ReceiveHealing(bonus, true, attacker.Guid);
            }
        }
    }

    // Touch: while Mutable Form is active, spells with a range of Touch and a casting time of an action have a
    // range of 10 feet
    private sealed class ModifyEffectDescriptionMutableFormTouch : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition is SpellDefinition { castingTime: ActivationTime.Action } &&
                   effectDescription.RangeType == RangeType.Touch;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            effectDescription.rangeType = RangeType.Distance;
            effectDescription.rangeParameter = 2;

            return effectDescription;
        }
    }

    private sealed class AttackReplaceWithCantripPsion : IAttackReplaceWithCantrip;
}
