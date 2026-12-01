using System.Collections;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using SolastaUnfinishedBusiness.Validators;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.CustomUI;
using static RuleDefinitions;
using static AttributeDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionSavingThrowAffinitys;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionSubclassChoices;

namespace SolastaUnfinishedBusiness.Subclasses;

[UsedImplicitly]
public sealed class CollegeOfDance : AbstractSubclass
{
    private const string Name = "CollegeOfDance";

    public CollegeOfDance()
    {
        // LEVEL 03

        // Dazzling Footwork

        const string DazzlingFootworkName = $"FeatureSet{Name}DazzlingFootwork";

        // Dance Virtuoso

        var abilityCheckAffinityDanceVirtuoso = FeatureDefinitionAbilityCheckAffinityBuilder
            .Create($"AbilityCheckAffinity{Name}DanceVirtuoso")
            .SetGuiPresentationNoContent(true)
            .BuildAndSetAffinityGroups(
                CharacterAbilityCheckAffinity.Advantage,
                abilityProficiencyPairs: (Charisma, SkillDefinitions.Performance))
            .AddToDB();

        // Unarmored Defense

        var attributeModifierUnarmoredDefense = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifier{Name}UnarmoredDefense")
            .SetGuiPresentation(DazzlingFootworkName, Category.Feature, Gui.NoLocalization)
            .SetDexPlusAbilityScore(ArmorClass, Charisma)
            .SetSituationalContext(SituationalContext.NotWearingArmorOrShield)
            .AddToDB();

        // Agile Strikes

        var featureAgileStrikes = FeatureDefinitionBuilder
            .Create($"Feature{Name}AgileStrikes")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new PowerOrSpellFinishedByMeAgileStrikes())
            .AddToDB();

        // Bardic Damage

        var featureBardicDamage = FeatureDefinitionBuilder
            .Create($"Feature{Name}BardicDamage")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new ModifyWeaponAttackModeBardicDamage())
            .AddToDB();

        var featureSetDazzlingFootwork = FeatureDefinitionFeatureSetBuilder
            .Create(DazzlingFootworkName)
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(
                abilityCheckAffinityDanceVirtuoso,
                attributeModifierUnarmoredDefense,
                featureAgileStrikes,
                featureBardicDamage)
            .AddToDB();

        // LEVEL 06

        // Inspiring Movement

        var conditionInspiringMovementSpeed = ConditionDefinitionBuilder
            .Create($"Condition{Name}InspiringMovement")
            .SetGuiPresentation(Category.Condition, Gui.EmptyContent, ConditionDefinitions.ConditionHasted)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionMovementAffinityBuilder
                    .Create($"MovementAffinity{Name}InspiringMovement")
                    .SetGuiPresentationNoContent(true)
                    .SetBaseSpeedAdditiveModifier(3)
                    .AddToDB())
            .AddToDB();

        var powerInspiringMovement = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}InspiringMovement")
            .SetGuiPresentation(Category.Feature, PowerBardGiveBardicInspiration)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.BardicInspiration)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                    .SetTargetingData(Side.Ally, RangeType.Distance, 6, TargetType.IndividualsUnique, 2)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(conditionInspiringMovementSpeed),
                        EffectFormBuilder.ConditionForm(ConditionDefinitions.ConditionDisengaging))
                    .SetCasterEffectParameters(PowerBardGiveBardicInspiration)
                    .Build())
            .AddToDB();

        // Tandem Footwork

        var featureTandemFootwork = FeatureDefinitionBuilder
            .Create($"Feature{Name}TandemFootwork")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureTandemFootwork.AddCustomSubFeatures(new InitiativeEndListenerTandemFootwork(featureTandemFootwork));

        // LEVEL 14

        // Leading Evasion

        var featureSetLeadingEvasion = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}LeadingEvasion")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(SavingThrowAffinityRogueEvasion)
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.CollegeOfDance, 256))
            .AddFeaturesAtLevel(3, featureSetDazzlingFootwork)
            .AddFeaturesAtLevel(6, powerInspiringMovement, featureTandemFootwork)
            .AddFeaturesAtLevel(14, featureSetLeadingEvasion)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Bard;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice => SubclassChoiceBardColleges;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private sealed class ModifyWeaponAttackModeBardicDamage : IModifyWeaponAttackMode
    {
        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem weapon,
            bool canAddAbilityDamageBonus)
        {
            if (attackMode == null ||
                !ValidatorsWeapon.IsUnarmed(attackMode) ||
                !ValidatorsCharacter.HasNoArmor(character) ||
                !ValidatorsCharacter.HasNoShield(character))
            {
                return;
            }

            // Dexterity instead of Strength for attack rolls
            CanUseAttribute.ChangeAttackModeAttributeIfBetter(
                character, attackMode, attackMode.AbilityScore, Dexterity, canAddAbilityDamageBonus);

            var dieType = character.GetBardicInspirationDieValue();
            var damage = attackMode.EffectDescription.FindFirstDamageForm();

            if (damage == null || dieType == DieType.D1)
            {
                return;
            }

            // Bardic Inspiration die (not expended) instead of the strike's normal damage
            damage.DamageType = DamageTypeBludgeoning;
            damage.DiceNumber = 1;
            damage.DieType = dieType;
        }
    }

    private sealed class PowerOrSpellFinishedByMeAgileStrikes : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (baseDefinition is not FeatureDefinitionPower power ||
                (power.RechargeRate != RechargeRate.BardicInspiration && power != PowerBardGiveBardicInspiration))
            {
                yield break;
            }

            var battle = Gui.Battle;
            var actingCharacter = action.ActingCharacter;
            var rulesetCharacter = actingCharacter.RulesetCharacter;

            if (battle == null ||
                rulesetCharacter is not RulesetCharacterHero hero ||
                hero.IsDeadOrDyingOrUnconscious ||
                !ValidatorsCharacter.HasNoArmor(hero) ||
                !ValidatorsCharacter.HasNoShield(hero))
            {
                yield break;
            }

            // prefers a target of the action, otherwise any enemy within reach
            var target = action.ActionParams.TargetCharacters
                .FirstOrDefault(x =>
                    x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                    x.Side != actingCharacter.Side &&
                    actingCharacter.IsWithinRange(x, 1));

            target ??= battle
                .GetContenders(actingCharacter, withinRange: 1)
                .FirstOrDefault();

            if (target == null)
            {
                yield break;
            }

            var unarmedStrike = hero.UnarmedStrikeDefinition;
            var attackMode = hero.TryRefreshAttackMode(
                ActionDefinitions.ActionType.NoCost,
                unarmedStrike,
                unarmedStrike.WeaponDescription,
                ValidatorsCharacter.IsFreeOffhandVanilla(hero),
                true,
                EquipmentDefinitions.SlotTypeOffHand,
                hero.attackModifiers,
                hero.FeaturesOrigin);

            attackMode.HasPriority = true;

            actingCharacter.MyExecuteActionAttack(
                ActionDefinitions.Id.AttackFree,
                target,
                attackMode,
                new ActionModifier());
        }
    }

    private sealed class InitiativeEndListenerTandemFootwork(FeatureDefinition featureTandemFootwork)
        : IInitiativeEndListener
    {
        public IEnumerator OnInitiativeEnded(GameLocationCharacter locationCharacter)
        {
            var battle = Gui.Battle;
            var rulesetCharacter = locationCharacter.RulesetCharacter;

            if (battle == null ||
                rulesetCharacter == null ||
                rulesetCharacter.IsIncapacitated ||
                rulesetCharacter.RemainingBardicInspirations <= 0)
            {
                yield break;
            }

            yield return locationCharacter.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                locationCharacter,
                "TandemFootwork",
                "CustomReactionTandemFootworkDescription".Localized(Category.Reaction),
                ReactionValidated);

            yield break;

            void ReactionValidated()
            {
                var currentBattle = Gui.Battle;

                if (currentBattle == null)
                {
                    return;
                }

                rulesetCharacter.UsedBardicInspiration++;
                rulesetCharacter.BardicInspirationAltered?.Invoke(
                    rulesetCharacter, rulesetCharacter.RemainingBardicInspirations);

                var dieType = rulesetCharacter.GetBardicInspirationDieValue();
                var roll = rulesetCharacter.RollDie(
                    dieType, RollContext.None, false, AdvantageType.None, out _, out _);

                var recipients = currentBattle
                    .GetContenders(
                        locationCharacter, isOppositeSide: false, hasToPerceivePerceiver: true, withinRange: 6)
                    .ToList();

                recipients.Add(locationCharacter);

                foreach (var recipient in recipients)
                {
                    currentBattle.ContenderModified(
                        recipient, GameLocationBattle.ContenderModificationMode.Remove, false, false);
                    recipient.LastInitiative += roll;
                    currentBattle.initiativeSortedContenders.Sort(currentBattle);
                    currentBattle.ContenderModified(
                        recipient, GameLocationBattle.ContenderModificationMode.Add, false, false);
                }

                rulesetCharacter.LogCharacterUsedFeature(
                    featureTandemFootwork,
                    "Feedback/&FeatureCollegeOfDanceTandemFootworkLine",
                    false,
                    (ConsoleStyleDuplet.ParameterType.AbilityInfo, Gui.FormatDieTitle(dieType)),
                    (ConsoleStyleDuplet.ParameterType.Initiative, roll.ToString()));
            }
        }
    }
}
