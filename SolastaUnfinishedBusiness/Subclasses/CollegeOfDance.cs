using System.Collections;
using System.Linq;
using JetBrains.Annotations;
using TA;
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

    private static FeatureDefinition _featureLeadingEvasionShare;

    // an ally that isn't incapacitated and has Leading Evasion within 5 feet shares it on Dexterity saving throws
    internal static bool HasSharedLeadingEvasion(RulesetActor actor, string savingThrowAbility)
    {
        if (_featureLeadingEvasionShare == null ||
            savingThrowAbility != Dexterity ||
            actor is not RulesetCharacter { IsDeadOrDyingOrUnconscious: false })
        {
            return false;
        }

        var self = GameLocationCharacter.GetFromActor(actor);

        if (self == null)
        {
            return false;
        }

        return ServiceRepository.GetService<IGameLocationCharacterService>().AllValidEntities.Any(x =>
            x != self &&
            x.Side == self.Side &&
            x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false, IsIncapacitated: false } bard &&
            bard.HasAnyFeature(_featureLeadingEvasionShare) &&
            x.IsWithinRange(self, 1));
    }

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

        // Inspiring Movement (Reaction): when an enemy you can see ends its turn within 5 feet of you, you expend one use of
        // Bardic Inspiration to move up to half your Speed, then an ally within 30 feet can use its Reaction to move up
        // to half its Speed. None of it provokes Opportunity Attacks. The game has no hook for a reaction to the end of a
        // turn that can yield (IOtherCharacterTurnEndedListener is void), so the listener starts a power that
        // does the movement, like the Guardian Pull of the Armorer. The ally is the first one in range, nearest first,
        // that accepts the prompt

        var powerInspiringMovement = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}InspiringMovement")
            .SetGuiPresentation(Category.Feature, PowerBardGiveBardicInspiration, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.BardicInspiration)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetCasterEffectParameters(PowerBardGiveBardicInspiration)
                    .Build())
            .AddToDB();

        powerInspiringMovement.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden, new PowerOrSpellFinishedByMeInspiringMovement(powerInspiringMovement));

        var featureInspiringMovement = FeatureDefinitionBuilder
            .Create($"Feature{Name}InspiringMovement")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureInspiringMovement.AddCustomSubFeatures(new InspiringMovementListener(powerInspiringMovement));

        var featureSetInspiringMovement = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}InspiringMovement")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(featureInspiringMovement, powerInspiringMovement)
            .AddToDB();

        // Tandem Footwork

        var featureTandemFootwork = FeatureDefinitionBuilder
            .Create($"Feature{Name}TandemFootwork")
            .SetGuiPresentation(Category.Feature)
            .AddToDB();

        featureTandemFootwork.AddCustomSubFeatures(new InitiativeEndListenerTandemFootwork(featureTandemFootwork));

        // LEVEL 14

        // Leading Evasion

        // marker for the sharing: creatures within 5 feet making the same Dexterity saving throw get the benefit too,
        // see HasSharedLeadingEvasion (called from RulesetActor.HasSpecialHalfDamage)
        _featureLeadingEvasionShare = FeatureDefinitionBuilder
            .Create($"Feature{Name}LeadingEvasionShare")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        var featureSetLeadingEvasion = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}LeadingEvasion")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet(SavingThrowAffinityRogueEvasion, _featureLeadingEvasionShare)
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.CollegeOfDance, 256))
            .AddFeaturesAtLevel(3, featureSetDazzlingFootwork)
            .AddFeaturesAtLevel(6, featureSetInspiringMovement, featureTandemFootwork)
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

    private sealed class InspiringMovementListener(FeatureDefinitionPower power) : IOtherCharacterTurnEndedListener
    {
        public void OnOtherCharacterTurnEnded(GameLocationCharacter owner, GameLocationCharacter ender)
        {
            var rulesetOwner = owner.RulesetCharacter;

            if (rulesetOwner is not { IsDeadOrDyingOrUnconscious: false } ||
                ender.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                !ender.IsOppositeSide(owner.Side) ||
                !owner.CanReact() ||
                !owner.IsWithinRange(ender, 1) ||
                !owner.CanPerceiveTarget(ender))
            {
                return;
            }

            var usablePower = PowerProvider.Get(power, rulesetOwner);

            if (rulesetOwner.GetRemainingUsesOfPower(usablePower) <= 0)
            {
                return;
            }

            owner.SpendActionType(ActionDefinitions.ActionType.Reaction);
            owner.MyExecuteActionPowerNoCost(usablePower, owner);
        }
    }

    private sealed class PowerOrSpellFinishedByMeInspiringMovement(FeatureDefinitionPower power)
        : IPowerOrSpellFinishedByMe
    {
        private const string InspiringMovement = "InspiringMovement";

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (baseDefinition != power || Gui.Battle == null)
            {
                yield break;
            }

            var owner = action.ActingCharacter;

            yield return ReactionMove.Move(owner, true);

            // then one ally within 30 feet can move up to half its Speed using its Reaction
            var allies = Gui.Battle
                .GetContenders(owner, isOppositeSide: false, withinRange: 6)
                .OrderBy(x => int3.Distance(owner.LocationPosition, x.LocationPosition))
                .ToArray();

            foreach (var ally in allies)
            {
                if (ally.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } || !ally.CanReact())
                {
                    continue;
                }

                var validated = false;

                yield return ally.MyReactToDoNothing(
                    ExtraActionId.DoNothingReaction,
                    ally,
                    InspiringMovement,
                    "CustomReactionInspiringMovementDescription".Formatted(Category.Reaction, owner.Name),
                    () => validated = true);

                if (!validated)
                {
                    continue;
                }

                yield return ReactionMove.Move(ally, true);

                yield break;
            }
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
