using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using TA;
using UnityEngine.AddressableAssets;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionSubclassChoices;

namespace SolastaUnfinishedBusiness.Subclasses;

// Sorrow Knight (D&D Beyond Drops, October 2026), Fighter subclass
[UsedImplicitly]
public sealed class MartialSorrowKnight : AbstractSubclass
{
    internal const string Name = "MartialSorrowKnight";

    private const int EmanationRadiusInCells = 2; // 10 feet
    private const int EmpatheticInquiryRangeInCells = 6; // 30 feet

    private static AssetReferenceSprite _iconSprite;

    private static FeatureDefinitionPower _powerPool;

    private static AssetReferenceSprite IconSprite =>
        _iconSprite ??= Sprites.GetSprite(Name, Resources.MartialSorrowKnight, 256);

    public MartialSorrowKnight()
    {
        // pool of Despairing Strike Dice: 3 at level 3, +1 at 10, +1 at 15 (die size handled by GetDieType)
        _powerPool = FeatureDefinitionPowerBuilder
            .Create("PowerPoolSorrowKnightDespairingStrike")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(HasModifiedUses.Marker, ModifyPowerVisibility.Hidden)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.ShortRest, 1, 0)
            .AddToDB();

        var hasDice = new ValidatorsValidatePowerUse(c => c.GetRemainingPowerUses(_powerPool) > 0);
        var limiter = new LimitEffectInstances("SorrowKnightDespairingStrike", _ => 1);

        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create("AdditionalDamageSorrowKnightDespairingStrike")
            .SetGuiPresentationNoContent(true)
            .SetDamageDice(DieType.D8, 1)
            .SetSpecificDamageType(DamageTypePsychic)
            .SetNotificationTag("DespairingStrike")
            .SetFrequencyLimit(FeatureLimitedUsage.None)
            .SetAttackModeOnly()
            .AddToDB();

        additionalDamage.AddCustomSubFeatures(new ModifyAdditionalDamageDieSize(additionalDamage));

        var poolIncrease3 = BuildPoolIncrease("Level03", 3);
        var poolIncrease10 = BuildPoolIncrease("Level10", 1);
        var poolIncrease15 = BuildPoolIncrease("Level15", 1);

        // LEVEL 03 options

        var abandoned = BuildOption(
            "Abandoned",
            additionalDamage, hasDice, limiter,
            DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn,
            AttributeDefinitions.Intelligence,
            ConditionDefinitions.ConditionDeafened,
            // Charmed makes the target regard its allies as enemies; negated by the same saving throw
            ConditionDefinitions.ConditionCharmed);

        var conditionDread = ConditionDefinitionBuilder
            .Create("ConditionSorrowKnightDreadAffected")
            .SetGuiPresentation("PowerSorrowKnightDread", Category.Feature, IconSprite)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionSavingThrowAffinityBuilder
                    .Create("SavingThrowAffinitySorrowKnightDread")
                    .SetGuiPresentation("PowerSorrowKnightDread", Category.Feature)
                    .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false,
                        AttributeDefinitions.AbilityScoreNames)
                    .AddToDB())
            .SetSpecialInterruptions(ConditionInterruption.SavingThrow)
            .AddToDB();

        var dread = BuildOption(
            "Dread",
            additionalDamage, hasDice, limiter,
            DurationType.Round, 1, (TurnOccurenceType)ExtraTurnOccurenceType.StartOfSourceTurn,
            null,
            conditionDread);

        // LEVEL 10 options

        var apathetic = BuildOption(
            "Apathetic",
            additionalDamage, hasDice, limiter,
            DurationType.Round, 1, (TurnOccurenceType)ExtraTurnOccurenceType.StartOfSourceTurn,
            AttributeDefinitions.Wisdom,
            ConditionDefinitions.ConditionIncapacitated);

        var conditionLostSpeedZero = ConditionDefinitionBuilder
            .Create("ConditionSorrowKnightLostNoSpeed")
            .SetGuiPresentation("PowerSorrowKnightLost", Category.Feature, IconSprite)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create("MovementAffinitySorrowKnightLostNoSpeed")
                    .SetGuiPresentation("PowerSorrowKnightLost", Category.Feature)
                    .SetBaseSpeedMultiplicativeModifier(0f)
                    .AddToDB())
            .AddToDB();

        var conditionLostHalfSpeed = ConditionDefinitionBuilder
            .Create("ConditionSorrowKnightLostHalfSpeed")
            .SetGuiPresentation("PowerSorrowKnightLost", Category.Feature, IconSprite)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create("MovementAffinitySorrowKnightLostHalfSpeed")
                    .SetGuiPresentation("PowerSorrowKnightLost", Category.Feature)
                    .SetBaseSpeedMultiplicativeModifier(0.5f)
                    .AddToDB())
            .AddToDB();

        var lost = BuildOption(
            "Lost",
            additionalDamage, hasDice, limiter,
            DurationType.Round, 1, TurnOccurenceType.EndOfTurn,
            AttributeDefinitions.Charisma,
            ConditionDefinitions.ConditionBlinded,
            // speed zero only on a failed save (Negates), halved speed always applies
            conditionLostSpeedZero,
            conditionLostHalfSpeed);

        var weary = BuildOption(
            "Weary",
            additionalDamage, hasDice, limiter,
            DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn,
            AttributeDefinitions.Constitution,
            ConditionDefinitions.ConditionExhausted);

        // LEVEL 03 Solemn Gaze

        var senseDarkvision120 = FeatureDefinitionSenseBuilder
            .Create(FeatureDefinitionSenses.SenseDarkvision, "SenseSorrowKnightDarkvision120")
            .SetGuiPresentationNoContent(true)
            .SetSense(SenseMode.Type.Darkvision, 24, 12)
            .AddToDB();

        var featureDarkvision = FeatureDefinitionBuilder
            .Create("FeatureSorrowKnightDarkvision")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new CustomLevelUpLogicDarkvision(senseDarkvision120))
            .AddToDB();

        var conditionEmotionsRead = ConditionDefinitionBuilder
            .Create("ConditionSorrowKnightEmpatheticInquiry")
            .SetGuiPresentation(Category.Condition)
            .SetConditionType(ConditionType.Detrimental)
            .SetSilent(Silent.WhenRemoved)
            .AddToDB();

        var powerEmpatheticInquiry = FeatureDefinitionPowerBuilder
            .Create("PowerSorrowKnightEmpatheticInquiry")
            .SetGuiPresentation(Category.Feature, IconSprite)
            .SetUsesAbilityBonus(ActivationTime.Action, RechargeRate.LongRest, AttributeDefinitions.Wisdom)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, EmpatheticInquiryRangeInCells,
                        TargetType.IndividualsUnique)
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Wisdom)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionEmotionsRead, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .Build())
            .AddToDB();

        var featureSetSolemnGaze = FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetSorrowKnightSolemnGaze")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(featureDarkvision, powerEmpatheticInquiry)
            .AddToDB();

        var featureSetDespairingStrikes = FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetSorrowKnightDespairingStrikes")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(_powerPool, poolIncrease3, abandoned, dread)
            .AddToDB();

        var featureSetUnsettledStrikes = FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetSorrowKnightUnsettledStrikes")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(poolIncrease10, apathetic, lost, weary)
            .AddToDB();

        // LEVEL 07 Dreaded Appearance

        var conditionFrightened = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionFrightened, "ConditionSorrowKnightDreadedAppearanceFrightened")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .AddToDB();

        var powerDreadedAppearanceEmanation = FeatureDefinitionPowerBuilder
            .Create("PowerSorrowKnightDreadedAppearanceEmanation")
            .SetGuiPresentation("PowerSorrowKnightDreadedAppearance", Category.Feature, IconSprite)
            .SetUsesFixed(ActivationTime.NoCost)
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Sphere, EmanationRadiusInCells)
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                        EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Wisdom)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypePsychic, 1, DieType.D8)
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionFrightened, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .Build())
            .AddToDB();

        // teleport up to 30 feet, then the emanation triggers (once per Short or Long Rest)
        var powerDreadedAppearance = FeatureDefinitionPowerBuilder
            .Create("PowerSorrowKnightDreadedAppearance")
            .SetGuiPresentation(Category.Feature, IconSprite)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.ShortRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, EmpatheticInquiryRangeInCells,
                        TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.TeleportToDestination)
                            .Build())
                    .UseQuickAnimations()
                    .SetParticleEffectParameters(SpellDefinitions.MistyStep)
                    .Build())
            .AddCustomSubFeatures(new PowerOrSpellFinishedByMeDreadedAppearance(powerDreadedAppearanceEmanation))
            .AddToDB();

        powerDreadedAppearance.AddCustomSubFeatures(new ModifyEffectDescriptionDieSize(powerDreadedAppearanceEmanation));

        // LEVEL 15 Grim Constitution (resistances only; the Hit Point maximum saving throw is not implemented)

        var featureSetGrimConstitution = FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetSorrowKnightGrimConstitution")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                FeatureDefinitionDamageAffinitys.DamageAffinityNecroticResistance,
                FeatureDefinitionDamageAffinitys.DamageAffinityPsychicResistance)
            .AddToDB();

        // LEVEL 18 Grieving Mantle

        var shadeForm = new ShadeForm();

        var featureShadeForm = FeatureDefinitionBuilder
            .Create("FeatureSorrowKnightShadeForm")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(shadeForm)
            .AddToDB();

        var conditionGrievingMantle = ConditionDefinitionBuilder
            .Create("ConditionSorrowKnightGrievingMantle")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetFeatures(
                featureShadeForm,
                FeatureDefinitionConditionAffinitys.ConditionAffinityCharmImmunity,
                FeatureDefinitionConditionAffinitys.ConditionAffinityFrightenedImmunity)
            .AddToDB();

        shadeForm.Condition = conditionGrievingMantle;
        shadeForm.Feature = featureShadeForm;

        var featureGrievingMantle = FeatureDefinitionBuilder
            .Create("FeatureSorrowKnightGrievingMantle")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new MagicEffectFinishedByMeGrievingMantle(conditionGrievingMantle))
            .AddToDB();

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, IconSprite)
            .AddFeaturesAtLevel(3, featureSetDespairingStrikes, featureSetSolemnGaze)
            .AddFeaturesAtLevel(7, powerDreadedAppearance, powerDreadedAppearanceEmanation)
            .AddFeaturesAtLevel(10, featureSetUnsettledStrikes)
            .AddFeaturesAtLevel(15, poolIncrease15, featureSetGrimConstitution)
            .AddFeaturesAtLevel(18, featureGrievingMantle)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Fighter;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        SubclassChoiceFighterMartialArchetypes;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static DieType GetDieType(RulesetCharacter character)
    {
        var level = character.GetSubclassLevel(CharacterClassDefinitions.Fighter, Name);

        return level switch
        {
            >= 15 => DieType.D12,
            >= 10 => DieType.D10,
            _ => DieType.D8
        };
    }

    private static FeatureDefinitionPowerUseModifier BuildPoolIncrease(string suffix, int number)
    {
        return FeatureDefinitionPowerUseModifierBuilder
            .Create($"PowerUseModifierSorrowKnightDespairingStrike{suffix}")
            .SetGuiPresentationNoContent(true)
            .SetFixedValue(_powerPool, number)
            .AddToDB();
    }

    // Builds one Despairing Strike option: an activation power that primes the next weapon attack with extra
    // Psychic damage, plus a shared pool reaction power that applies the effect and spends the die on a hit
    private static FeatureDefinitionPower BuildOption(
        string option,
        FeatureDefinitionAdditionalDamage additionalDamage,
        IValidatePowerUse hasDice,
        LimitEffectInstances limiter,
        DurationType durationType,
        int durationValue,
        TurnOccurenceType turnOccurence,
        string saveAbility,
        ConditionDefinition condition,
        params ConditionDefinition[] extraConditions)
    {
        var name = $"PowerSorrowKnight{option}";

        var effectForms = new List<EffectForm>();

        // the first condition is the one negated by the saving throw (if any)
        var formBuilder = EffectFormBuilder.Create().SetConditionForm(condition, ConditionForm.ConditionOperation.Add);

        if (saveAbility != null)
        {
            formBuilder.HasSavingThrow(EffectSavingThrowType.Negates);
        }

        effectForms.Add(formBuilder.Build());

        for (var i = 0; i < extraConditions.Length; i++)
        {
            var extraBuilder = EffectFormBuilder
                .Create()
                .SetConditionForm(extraConditions[i], ConditionForm.ConditionOperation.Add);

            // for Lost: index 0 is the speed zero on fail, index 1 is half speed that always applies
            if (i == 0 && saveAbility != null)
            {
                extraBuilder.HasSavingThrow(EffectSavingThrowType.Negates);
            }

            effectForms.Add(extraBuilder.Build());
        }

        var effectBuilder = EffectDescriptionBuilder
            .Create()
            .SetTargetingData(Side.Enemy, RangeType.MeleeHit, 1, TargetType.IndividualsUnique)
            .SetDurationData(durationType, durationValue, turnOccurence);

        if (saveAbility != null)
        {
            effectBuilder.SetSavingThrowData(false, saveAbility, false,
                EffectDifficultyClassComputation.AbilityScoreAndProficiency, AttributeDefinitions.Wisdom);
        }

        var reactionPower = FeatureDefinitionPowerSharedPoolBuilder
            .Create($"{name}React")
            .SetGuiPresentation(name, Category.Feature, IconSprite)
            .SetSharedPool(ActivationTime.OnAttackHitAuto, _powerPool)
            .SetEffectDescription(effectBuilder.SetEffectForms(effectForms.ToArray()).Build())
            .AddToDB();

        reactionPower.AddCustomSubFeatures(ForcePowerUseInSpendPowerAction.Marker);

        return FeatureDefinitionPowerBuilder
            .Create($"{name}Activate")
            .SetGuiPresentation(name, Category.Feature, IconSprite)
            .SetShowCasting(false)
            .AddCustomSubFeatures(limiter, hasDice)
            .SetUniqueInstance()
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetDurationData(DurationType.Round)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(
                            ConditionDefinitionBuilder
                                .Create($"Condition{name}")
                                .SetGuiPresentation(name, Category.Feature, IconSprite)
                                .SetPossessive()
                                .SetSpecialInterruptions(ExtraConditionInterruption.AttacksWithWeaponOrUnarmed)
                                .SetFeatures(additionalDamage, reactionPower)
                                .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
                                .AddToDB()))
                    .Build())
            .AddToDB();
    }

    private sealed class ModifyAdditionalDamageDieSize(
        FeatureDefinitionAdditionalDamage additionalDamage) : IModifyAdditionalDamage
    {
        public void ModifyAdditionalDamage(
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            FeatureDefinitionAdditionalDamage featureDefinitionAdditionalDamage,
            List<EffectForm> actualEffectForms,
            ref DamageForm damageForm)
        {
            if (featureDefinitionAdditionalDamage != additionalDamage)
            {
                return;
            }

            damageForm.dieType = GetDieType(attacker.RulesetCharacter);
        }
    }

    private sealed class ModifyEffectDescriptionDieSize(FeatureDefinitionPower power) : IModifyEffectDescription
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
            var damageForm = effectDescription.EffectForms
                .FirstOrDefault(x => x.FormType == EffectForm.EffectFormType.Damage)?.DamageForm;

            if (damageForm != null)
            {
                damageForm.dieType = GetDieType(character);
            }

            return effectDescription;
        }
    }

    //
    // Solemn Gaze: Darkvision 60 feet, or +60 feet if the character already has Darkvision
    //

    private sealed class CustomLevelUpLogicDarkvision(FeatureDefinitionSense senseDarkvision120) : ICustomLevelUpLogic
    {
        public void ApplyFeature(RulesetCharacterHero hero, string tag)
        {
            hero.ActiveFeatures[tag]
                .TryAdd(hero.FeaturesByType<FeatureDefinitionSense>()
                    .Any(x => x.SenseType == SenseMode.Type.Darkvision)
                    ? senseDarkvision120
                    : FeatureDefinitionSenses.SenseDarkvision);
        }

        public void RemoveFeature(RulesetCharacterHero hero, string tag)
        {
            // empty
        }
    }

    private sealed class PowerOrSpellFinishedByMeDreadedAppearance(FeatureDefinitionPower powerEmanation)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (baseDefinition.Name != "PowerSorrowKnightDreadedAppearance")
            {
                yield break;
            }

            var attacker = action.ActingCharacter;
            var usablePower = PowerProvider.Get(powerEmanation, attacker.RulesetCharacter);

            // every enemy within 10 feet of where the Sorrow Knight teleported to
            var targets = ServiceRepository.GetService<IGameLocationCharacterService>().AllValidEntities
                .Where(x => x.Side != attacker.Side &&
                            x.Side != Side.Neutral &&
                            x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                            attacker.IsWithinRange(x, EmanationRadiusInCells))
                .ToArray();

            if (targets.Length > 0)
            {
                attacker.MyExecuteActionPowerNoCost(usablePower, targets);
            }
        }
    }

    //
    // Grieving Mantle
    //

    private sealed class MagicEffectFinishedByMeGrievingMantle(ConditionDefinition conditionGrievingMantle)
        : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var baseDefinition = action.ActionParams.RulesetEffect?.SourceDefinition;

            if (!baseDefinition || !baseDefinition.Name.StartsWith("PowerFighterActionSurge"))
            {
                yield break;
            }

            var rulesetCharacter = attacker.RulesetCharacter;

            rulesetCharacter.InflictCondition(
                conditionGrievingMantle.Name,
                DurationType.Minute,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                conditionGrievingMantle.Name,
                0,
                0,
                0);
        }
    }

    // Shade Form: when hit by an attack roll, reaction to turn the hit into a miss (damage reduced to 0)
    private sealed class ShadeForm : ITryAlterOutcomeAttack
    {
        internal ConditionDefinition Condition { get; set; }
        internal FeatureDefinition Feature { get; set; }

        public int HandlerPriority => -10;

        public IEnumerator OnTryAlterOutcomeAttack(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            ActionModifier actionModifier,
            RulesetAttackMode attackMode,
            RulesetEffect rulesetEffect)
        {
            if (action.AttackRollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                helper != defender ||
                !defender.CanReact() ||
                !defender.RulesetCharacter.HasConditionOfType(Condition.Name))
            {
                yield break;
            }

            var guiMe = new GuiCharacter(defender);
            var guiTarget = new GuiCharacter(attacker);

            yield return defender.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                "SorrowKnightShadeForm",
                "CustomReactionSorrowKnightShadeFormDescription"
                    .Formatted(Category.Reaction, guiMe.Name, guiTarget.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                action.AttackRollOutcome = RollOutcome.Failure;
                defender.RulesetCharacter.LogCharacterUsedFeature(Feature);
            }
        }
    }
}
