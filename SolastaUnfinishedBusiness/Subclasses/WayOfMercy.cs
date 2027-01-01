using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Subclasses;

// Warrior of Mercy (2024 Player's Handbook), Monk subclass
//
// Deviations: Hand of Harm is offered after a hit (once per turn) and spends the Focus Point when used. Replacing a
// Flurry of Blows strike with Hand of Healing is a free Hand of Healing that burns one of the Flurry's bonus attacks.
// Physician's Touch removes every one of Blinded, Deafened, Paralyzed, Poisoned and Stunned instead of one chosen
// condition. The Flurry of Healing and Harm uses are a hidden pool of the Wisdom modifier (minimum one) per long rest.
[UsedImplicitly]
public sealed class WayOfMercy : AbstractSubclass
{
    internal const string Name = "WayOfMercy";

    private const string HarmMarker = "HandOfHarm";
    private const string HealMarker = "HandOfHealingFlurry";

    private static FeatureDefinitionPower _powerFlurryUses;

    public WayOfMercy()
    {
        // LEVEL 03

        // Hand of Harm

        var powerHandOfHarm = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}HandOfHarm")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerMonkStunningStrike)
            .SetUsesFixed(ActivationTime.OnAttackHit, RechargeRate.KiPoints, 1, 1)
            .SetShowCasting(false)
            .SetEffectDescription(BuildHarmEffect())
            .AddToDB();

        var powerHandOfHarmFree = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}HandOfHarmFlurry")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerMonkStunningStrike)
            .SetUsesFixed(ActivationTime.OnAttackHit)
            .SetShowCasting(false)
            .SetEffectDescription(BuildHarmEffect())
            .AddToDB();

        _powerFlurryUses = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}FlurryOfHealingAndHarmUses")
            .SetGuiPresentationNoContent(true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .AddCustomSubFeatures(
                ModifyPowerVisibility.Hidden,
                HasModifiedUses.Marker,
                new ModifyPowerPoolAmountFlurryUses())
            .AddToDB();

        powerHandOfHarm.AddCustomSubFeatures(
            new ModifyEffectDescriptionHarm(powerHandOfHarm, powerHandOfHarmFree),
            new MagicEffectFinishedByMeHarm(false),
            new RestrictReactionAttackMode((_, attacker, _, mode, _) =>
                ValidatorsWeapon.IsUnarmed(mode) && attacker.OnceInMyTurnIsValid(HarmMarker)));

        powerHandOfHarmFree.AddCustomSubFeatures(
            new ModifyEffectDescriptionHarm(powerHandOfHarm, powerHandOfHarmFree),
            new MagicEffectFinishedByMeHarm(true),
            new RestrictReactionAttackMode((_, attacker, _, mode, _) =>
                ValidatorsWeapon.IsUnarmed(mode) &&
                attacker.OnceInMyTurnIsValid(HarmMarker) &&
                attacker.RulesetCharacter.GetClassLevel(CharacterClassDefinitions.Monk) >= 11 &&
                attacker.RulesetCharacter.HasConditionOfType(ConditionFlurryOfBlows) &&
                HasFlurryUses(attacker.RulesetCharacter)));

        // Hand of Healing

        var powerHandOfHealing = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}HandOfHealing")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerFunctionGoodberryHealing)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.KiPoints, 1, 1)
            .SetEffectDescription(BuildHealEffect())
            .AddToDB();

        powerHandOfHealing.AddCustomSubFeatures(new ModifyEffectDescriptionHeal(powerHandOfHealing));

        var powerHandOfHealingFlurry = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}HandOfHealingFlurry")
            .SetGuiPresentation(Category.Feature, FeatureDefinitionPowers.PowerFunctionGoodberryHealing)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetEffectDescription(BuildHealEffect())
            .AddToDB();

        powerHandOfHealingFlurry.AddCustomSubFeatures(
            new ModifyEffectDescriptionHeal(powerHandOfHealingFlurry),
            ValidatorsValidatePowerUse.HasBonusAttackAvailable,
            new ValidatorsValidatePowerUse(
                ValidatorsCharacter.HasAnyOfConditions(ConditionFlurryOfBlows),
                CanReplaceStrikeWithHealing),
            new PowerOrSpellFinishedByMeHealFlurry());

        // Implements of Mercy

        var proficiencySkills = FeatureDefinitionProficiencyBuilder
            .Create($"Proficiency{Name}ImplementsOfMercySkills")
            .SetGuiPresentationNoContent(true)
            .SetProficiencies(ProficiencyType.SkillOrExpertise, SkillDefinitions.Insight, SkillDefinitions.Medecine)
            .AddToDB();

        var proficiencyTool = FeatureDefinitionProficiencyBuilder
            .Create($"Proficiency{Name}ImplementsOfMercyTool")
            .SetGuiPresentationNoContent(true)
            .SetProficiencies(ProficiencyType.ToolOrExpertise, ToolTypeDefinitions.HerbalismKitType.Name)
            .AddToDB();

        var featureSetImplementsOfMercy = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ImplementsOfMercy")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(proficiencySkills, proficiencyTool)
            .AddToDB();

        var featureSetHands = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}HandOfHarmAndHealing")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(
                powerHandOfHarm, powerHandOfHarmFree, powerHandOfHealing, powerHandOfHealingFlurry, _powerFlurryUses)
            .AddToDB();

        // LEVEL 06

        // Physician's Touch (Hand of Harm poisons and Hand of Healing cures, see the effect modifiers)

        var featurePhysiciansTouch = FeatureDefinitionBuilder
            .Create($"Feature{Name}PhysiciansTouch")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        // LEVEL 11

        // Flurry of Healing and Harm

        var featureFlurryOfHealingAndHarm = FeatureDefinitionBuilder
            .Create($"Feature{Name}FlurryOfHealingAndHarm")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        // LEVEL 17

        // Hand of Ultimate Mercy

        var powerUltimateMercy = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}HandOfUltimateMercy")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Revivify)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .SetRequiredCondition(ConditionDefinitions.ConditionDead)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetReviveForm(
                                86400,
                                ReviveHitPoints.One,
                                ConditionDefinitions.ConditionBlinded,
                                ConditionDefinitions.ConditionDeafened,
                                ConditionDefinitions.ConditionParalyzed,
                                ConditionDefinitions.ConditionPoisoned,
                                GetStunned())
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetHealingForm(HealingComputation.Dice, 0, DieType.D10, 4, false,
                                HealingCap.MaximumHitPoints)
                            .Build())
                    .SetParticleEffectParameters(SpellDefinitions.Revivify)
                    .Build())
            .AddToDB();

        powerUltimateMercy.AddCustomSubFeatures(
            new ModifyEffectDescriptionUltimateMercy(powerUltimateMercy),
            new ValidatorsValidatePowerUse(c => c.RemainingKiPoints >= 5),
            new PowerOrSpellFinishedByMeUltimateMercy());

        //
        // MAIN
        //

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.WayOfMercy, 256))
            .AddFeaturesAtLevel(3, featureSetHands, featureSetImplementsOfMercy)
            .AddFeaturesAtLevel(6, featurePhysiciansTouch)
            .AddFeaturesAtLevel(11, featureFlurryOfHealingAndHarm)
            .AddFeaturesAtLevel(17, powerUltimateMercy)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Monk;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceMonkMonasticTraditions;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static ConditionDefinition GetStunned()
    {
        return DatabaseRepository.GetDatabase<ConditionDefinition>().GetElement("ConditionStunned");
    }

    private static int WisdomModifier(RulesetCharacter character)
    {
        return AttributeDefinitions.ComputeAbilityScoreModifier(
            character.TryGetAttributeValue(AttributeDefinitions.Wisdom));
    }

    private static bool HasFlurryUses(RulesetCharacter character)
    {
        return character.GetRemainingUsesOfPower(PowerProvider.Get(_powerFlurryUses, character)) > 0;
    }

    private static bool CanReplaceStrikeWithHealing(RulesetCharacter character)
    {
        var hero = GameLocationCharacter.GetFromActor(character);

        if (hero == null)
        {
            return false;
        }

        return character.GetClassLevel(CharacterClassDefinitions.Monk) >= 11
            ? HasFlurryUses(character)
            : hero.OncePerTurnIsValid(HealMarker);
    }

    private static EffectDescription BuildHarmEffect()
    {
        return EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfSourceTurn)
            .SetTargetingData(Side.Enemy, RangeType.MeleeHit, 1, TargetType.Individuals)
            .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeNecrotic, 1, DieType.D6))
            .SetParticleEffectParameters(SpellDefinitions.VampiricTouch)
            .Build();
    }

    private static EffectDescription BuildHealEffect()
    {
        return EffectDescriptionBuilder
            .Create()
            .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
            .SetEffectForms(
                EffectFormBuilder
                    .Create()
                    .SetHealingForm(HealingComputation.Dice, 0, DieType.D6, 1, false, HealingCap.MaximumHitPoints)
                    .Build())
            .SetParticleEffectParameters(SpellDefinitions.CureWounds)
            .Build();
    }

    //
    // Hand of Harm: Martial Arts die plus Wisdom modifier, Poisoned from level 6
    //

    private sealed class ModifyEffectDescriptionHarm(FeatureDefinitionPower power, FeatureDefinitionPower powerFree)
        : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition == power || definition == powerFree;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var damageForm = effectDescription.FindFirstDamageForm();

            if (damageForm != null)
            {
                damageForm.DieType = character.GetMonkDieType();
                damageForm.BonusDamage = WisdomModifier(character);
            }

            if (character.GetClassLevel(CharacterClassDefinitions.Monk) >= 6 &&
                effectDescription.EffectForms.All(x => x.FormType != EffectForm.EffectFormType.Condition))
            {
                effectDescription.EffectForms.Add(
                    EffectFormBuilder.ConditionForm(ConditionDefinitions.ConditionPoisoned));
            }

            return effectDescription;
        }
    }

    private sealed class MagicEffectFinishedByMeHarm(bool free) : IActionFinishedByMe
    {
        public IEnumerator OnActionFinishedByMe(CharacterAction action)
        {
            if (action.ActionParams.RulesetEffect?.SourceDefinition.Name !=
                (free ? $"Power{Name}HandOfHarmFlurry" : $"Power{Name}HandOfHarm"))
            {
                yield break;
            }

            var attacker = action.ActingCharacter;

            attacker.UsedSpecialFeatures.TryAdd(HarmMarker, 1);

            if (free)
            {
                attacker.RulesetCharacter.UsePower(PowerProvider.Get(_powerFlurryUses, attacker.RulesetCharacter));
            }
        }
    }

    //
    // Hand of Healing: Martial Arts die plus Wisdom modifier, and Physician's Touch from level 6
    //

    private sealed class ModifyEffectDescriptionHeal(FeatureDefinitionPower power) : IModifyEffectDescription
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
            var healingForm = effectDescription.EffectForms
                .FirstOrDefault(x => x.FormType == EffectForm.EffectFormType.Healing)?.HealingForm;

            if (healingForm != null)
            {
                healingForm.DieType = character.GetMonkDieType();
                healingForm.BonusHealing = WisdomModifier(character);
            }

            if (character.GetClassLevel(CharacterClassDefinitions.Monk) >= 6 &&
                effectDescription.EffectForms.All(x => x.FormType != EffectForm.EffectFormType.Condition))
            {
                foreach (var condition in new[]
                         {
                             ConditionDefinitions.ConditionBlinded, ConditionDefinitions.ConditionDeafened,
                             ConditionDefinitions.ConditionParalyzed, ConditionDefinitions.ConditionPoisoned,
                             GetStunned()
                         })
                {
                    effectDescription.EffectForms.Add(
                        EffectFormBuilder.RemoveConditionForm(condition));
                }
            }

            return effectDescription;
        }
    }

    private sealed class PowerOrSpellFinishedByMeHealFlurry : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var actingCharacter = action.ActingCharacter;
            var rulesetCharacter = actingCharacter.RulesetCharacter;

            if (rulesetCharacter.GetClassLevel(CharacterClassDefinitions.Monk) >= 11)
            {
                rulesetCharacter.UsePower(PowerProvider.Get(_powerFlurryUses, rulesetCharacter));
            }
            else
            {
                actingCharacter.UsedSpecialFeatures.TryAdd(HealMarker, 1);
            }

            actingCharacter.BurnOneBonusAttack();

            yield break;
        }
    }

    // Wisdom modifier (minimum one) uses: the pool has one use and adds the rest
    private sealed class ModifyPowerPoolAmountFlurryUses : IModifyPowerPoolAmount
    {
        public FeatureDefinitionPower PowerPool => _powerFlurryUses;

        public int PoolChangeAmount(RulesetCharacter character)
        {
            return character.GetClassLevel(CharacterClassDefinitions.Monk) < 11
                ? -1
                : System.Math.Max(0, WisdomModifier(character) - 1);
        }
    }

    //
    // Hand of Ultimate Mercy: 4d10 plus Wisdom modifier, and 5 Focus Points
    //

    private sealed class ModifyEffectDescriptionUltimateMercy(FeatureDefinitionPower power) : IModifyEffectDescription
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
            var healingForm = effectDescription.EffectForms
                .FirstOrDefault(x => x.FormType == EffectForm.EffectFormType.Healing)?.HealingForm;

            if (healingForm != null)
            {
                healingForm.BonusHealing = WisdomModifier(character);
            }

            return effectDescription;
        }
    }

    private sealed class PowerOrSpellFinishedByMeUltimateMercy : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;

            rulesetCharacter.UsedKiPoints += 5;
            rulesetCharacter.KiPointsAltered?.Invoke(rulesetCharacter, rulesetCharacter.RemainingKiPoints);

            yield break;
        }
    }
}
