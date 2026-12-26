using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;

namespace SolastaUnfinishedBusiness.Subclasses;

// Great Old One Patron (2024 tabletop, Player's Handbook), Warlock subclass
[UsedImplicitly]
public sealed class PatronGreatOldOne : AbstractSubclass
{
    private const string Name = "PatronGreatOldOne";

    private static ConditionDefinition _conditionClairvoyant;
    private static FeatureDefinitionPower _powerClairvoyantCombatant;

    public PatronGreatOldOne()
    {
        // LEVEL 01 (3 in the book, Warlock patrons are chosen at level 1 in the game)

        // Great Old One Spells (the game lacks Detect Thoughts, Phantasmal Force, Clairvoyance, Hunger of Hadar,
        // Summon Aberration and Modify Memory, which are swapped for spells of the same level)

        var autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation(Category.Feature)
            .SetAutoTag("Patron")
            .SetSpellcastingClass(CharacterClassDefinitions.Warlock)
            .AddPreparedSpellGroup(3, SeeInvisibility, SpellsContext.DissonantWhispers, Blindness, HideousLaughter)
            .AddPreparedSpellGroup(5, Slow, HypnoticPattern)
            .AddPreparedSpellGroup(7, Confusion, PhantasmalKiller)
            .AddPreparedSpellGroup(9, DominatePerson, SpellsContext.Telekinesis)
            .AddToDB();

        // Awakened Mind (the telepathic connection is a condition on the creature)

        var conditionTelepathicLink = ConditionDefinitionBuilder
            .Create($"Condition{Name}TelepathicLink")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBranded)
            .SetPossessive()
            .AddToDB();

        var powerAwakenedMind = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}AwakenedMind")
            .SetGuiPresentation(Category.Feature, DetectEvilAndGood)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionTelepathicLink))
                    .SetParticleEffectParameters(DetectEvilAndGood)
                    .Build())
            .AddToDB();

        powerAwakenedMind.AddCustomSubFeatures(new ModifyEffectDescriptionAwakenedMind(powerAwakenedMind));

        // Psychic Spells (Tier 2: always on, Warlock spells that deal damage deal Psychic damage)

        var featurePsychicSpells = FeatureDefinitionBuilder
            .Create($"Feature{Name}PsychicSpells")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ModifyEffectDescriptionPsychicSpells())
            .AddToDB();

        // LEVEL 06

        // Clairvoyant Combatant (Tier 2: used automatically when you form the bond with Awakened Mind, and it is
        // only regained on a Short Rest, not with a Pact Magic spell slot)

        _conditionClairvoyant = ConditionDefinitionBuilder
            .Create($"Condition{Name}ClairvoyantCombatant")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDazzled)
            .Detrimental()
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create($"CombatAffinity{Name}ClairvoyantCombatant")
                    .SetGuiPresentation($"Condition{Name}ClairvoyantCombatant", Category.Condition,
                        Gui.NoLocalization)
                    .SetMyAttackAdvantage(AdvantageType.Disadvantage)
                    .SetAttackOnMeAdvantage(AdvantageType.Advantage)
                    .SetSituationalContext((SituationalContext)ExtraSituationalContext.IsConditionSource)
                    .AddToDB())
            .AddToDB();

        _powerClairvoyantCombatant = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ClairvoyantCombatant")
            .SetGuiPresentation(Category.Feature, Bane)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.ShortRest)
            .SetExplicitAbilityScore(AttributeDefinitions.Charisma)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 6, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(_conditionClairvoyant, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(Bane)
                    .Build())
            .AddToDB();

        _powerClairvoyantCombatant.AddCustomSubFeatures(
            new ModifyEffectDescriptionAwakenedMind(_powerClairvoyantCombatant),
            ModifyPowerVisibility.Hidden);

        powerAwakenedMind.AddCustomSubFeatures(new PowerOrSpellFinishedByMeAwakenedMind());

        // LEVEL 10

        // Eldritch Hex (Tier 2: a Bonus Action power that is regained on a Short Rest instead of casting Hex)

        var conditionHexed = ConditionDefinitionBuilder
            .Create($"Condition{Name}EldritchHexed")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBranded)
            .Detrimental()
            .SetPossessive()
            .AddToDB();

        var additionalDamageHex = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{Name}EldritchHex")
            .SetGuiPresentationNoContent(true)
            .SetNotificationTag("EldritchHex")
            .SetDamageDice(DieType.D6, 1)
            .SetSpecificDamageType(DamageTypeNecrotic)
            .SetTargetCondition(conditionHexed, AdditionalDamageTriggerCondition.TargetHasCondition)
            .AddToDB();

        var conditionHexAttacker = ConditionDefinitionBuilder
            .Create($"Condition{Name}EldritchHexAttacker")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(additionalDamageHex)
            .AddToDB();

        var powerHex = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}EldritchHex")
            .SetGuiPresentation(Category.Feature, Bane)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.ShortRest)
            .AddToDB();

        var hexPowers = new List<FeatureDefinitionPower>();

        foreach (var ability in new[]
                 {
                     AttributeDefinitions.Strength, AttributeDefinitions.Dexterity, AttributeDefinitions.Constitution,
                     AttributeDefinitions.Intelligence, AttributeDefinitions.Wisdom, AttributeDefinitions.Charisma
                 })
        {
            var conditionAbility = ConditionDefinitionBuilder
                .Create($"Condition{Name}EldritchHexed{ability}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBranded)
                .Detrimental()
                .SetPossessive()
                .SetFeatures(
                    FeatureDefinitionSavingThrowAffinityBuilder
                        .Create($"SavingThrowAffinity{Name}EldritchHex{ability}")
                        .SetGuiPresentation($"Condition{Name}EldritchHexed{ability}", Category.Condition,
                            Gui.NoLocalization)
                        .SetAffinities(CharacterSavingThrowAffinity.Disadvantage, false, ability)
                        .AddToDB())
                .AddToDB();

            hexPowers.Add(FeatureDefinitionPowerSharedPoolBuilder
                .Create($"Power{Name}EldritchHex{ability}")
                .SetGuiPresentation(Category.Feature, Bane)
                .SetSharedPool(ActivationTime.BonusAction, powerHex)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Hour, 1)
                        .SetTargetingData(Side.Enemy, RangeType.Distance, 18, TargetType.IndividualsUnique)
                        .SetEffectForms(
                            EffectFormBuilder.ConditionForm(conditionHexed),
                            EffectFormBuilder.ConditionForm(conditionAbility),
                            EffectFormBuilder.ConditionForm(
                                conditionHexAttacker, ConditionForm.ConditionOperation.Add, true, true))
                        .SetParticleEffectParameters(Bane)
                        .Build())
                .AddToDB());
        }

        PowerBundle.RegisterPowerBundle(powerHex, true, hexPowers);

        // Thought Shield (Tier 2: the damage returned is half the roll, which is what you take with the Resistance)

        var featureThoughtShield = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ThoughtShield")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(DamageAffinityPsychicResistance)
            .AddToDB();

        // LEVEL 14

        // Create Thrall (Tier 2: Summon spells have no Concentration and last 1 minute, and the creatures summoned
        // gain Temporary Hit Points)

        var featureCreateThrall = FeatureDefinitionBuilder
            .Create($"Feature{Name}CreateThrall")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new CreateThrallBehavior())
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.PatronGreatOldOne, 256))
            .AddFeaturesAtLevel(1, autoPreparedSpells, powerAwakenedMind, featurePsychicSpells)
            .AddFeaturesAtLevel(6, _powerClairvoyantCombatant)
            .AddFeaturesAtLevel(10, powerHex, featureThoughtShield)
            .AddFeaturesAtLevel(14, featureCreateThrall)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Warlock;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceWarlockOtherworldlyPatrons;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static int WarlockLevel(RulesetCharacter character)
    {
        return character.GetClassLevel(CharacterClassDefinitions.Warlock);
    }

    // called on RulesetCharacter.IsComponentVerbalValid and IsComponentSomaticValid
    // Psychic Spells: Warlock Enchantment and Illusion spells can be cast without Verbal or Somatic components
    internal static void ValidatePsychicSpells(
        RulesetCharacter caster, SpellDefinition spell, ref bool result, ref string failure)
    {
        if (result ||
            (spell.SchoolOfMagic != SchoolOfMagicDefinitions.SchoolEnchantment.Name &&
             spell.SchoolOfMagic != SchoolOfMagicDefinitions.SchoolIllusion.Name) ||
            caster.GetSubclassLevel(CharacterClassDefinitions.Warlock, Name) < 1 ||
            caster.GetClassSpellRepertoire(CharacterClassDefinitions.Warlock)?.HasKnowledgeOfSpell(spell) != true)
        {
            return;
        }

        result = true;
        failure = string.Empty;
    }

    private static bool _reflecting;

    // called on RulesetActor.InflictDamage before the damage is reduced. Thought Shield gives Resistance to Psychic
    // damage, so the creature takes the damage you would take, half of the roll
    internal static void OnInflictDamageThoughtShield(
        RulesetImplementationDefinitions.ApplyFormsParams formsParams, int rolledDamage, string damageType)
    {
        if (_reflecting ||
            damageType != DamageTypePsychic ||
            formsParams.targetCharacter is not RulesetCharacter { IsDeadOrDyingOrUnconscious: false } target ||
            formsParams.sourceCharacter is not { } source ||
            source == target ||
            target.GetSubclassLevel(CharacterClassDefinitions.Warlock, Name) < 10)
        {
            return;
        }

        var amount = rolledDamage / 2;
        var attacker = GameLocationCharacter.GetFromActor(source);
        var defender = GameLocationCharacter.GetFromActor(target);

        if (amount <= 0 || attacker == null || defender == null)
        {
            return;
        }

        _reflecting = true;

        try
        {
            PsionDisciplines.InflictDamage(defender, attacker, amount, DamageTypePsychic);
        }
        finally
        {
            _reflecting = false;
        }
    }

    private static bool IsWarlockSpell(RulesetEffect effect)
    {
        return effect is RulesetEffectSpell { SpellRepertoire.SpellCastingClass: { } klass } &&
               klass == CharacterClassDefinitions.Warlock;
    }

    // the connection and the duration of Clairvoyant Combatant last a number of minutes equal to the Warlock level
    private sealed class PowerOrSpellFinishedByMeAwakenedMind : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var attacker = action.ActingCharacter;
            var rulesetAttacker = attacker.RulesetCharacter;
            var target = action.ActionParams.TargetCharacters.FirstOrDefault();

            if (target == null ||
                !target.IsOppositeSide(attacker.Side) ||
                rulesetAttacker.GetSubclassLevel(CharacterClassDefinitions.Warlock, Name) < 6)
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(_powerClairvoyantCombatant, rulesetAttacker);

            if (rulesetAttacker.GetRemainingUsesOfPower(usablePower) <= 0)
            {
                yield break;
            }

            attacker.MyExecuteActionPowerNoCost(usablePower, target);
        }
    }

    private sealed class ModifyEffectDescriptionAwakenedMind(FeatureDefinitionPower power) : IModifyEffectDescription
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
            effectDescription.durationParameter = WarlockLevel(character);

            return effectDescription;
        }
    }

    private sealed class ModifyEffectDescriptionPsychicSpells : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition is SpellDefinition && effectDescription != null;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            if (!IsWarlockSpell(rulesetEffect))
            {
                return effectDescription;
            }

            foreach (var form in effectDescription.EffectForms
                         .Where(x => x.FormType == EffectForm.EffectFormType.Damage &&
                                     x.DamageForm.DamageType != DamageTypePsychic))
            {
                form.DamageForm.DamageType = DamageTypePsychic;
            }

            return effectDescription;
        }
    }

    private sealed class CreateThrallBehavior : IModifyConcentrationRequirement, IModifyEffectDescription,
        IMagicEffectFinishedByMe
    {
        public bool RequiresConcentration(RulesetCharacter rulesetCharacter, RulesetEffectSpell rulesetEffectSpell)
        {
            return !IsSummon(rulesetEffectSpell.SpellDefinition, rulesetEffectSpell) &&
                   rulesetEffectSpell.SpellDefinition.RequiresConcentration;
        }

        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition is SpellDefinition spell &&
                   spell.Name.StartsWith("Summon") &&
                   effectDescription != null &&
                   effectDescription.DurationType != DurationType.Instantaneous;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            if (!IsWarlockSpell(rulesetEffect))
            {
                return effectDescription;
            }

            effectDescription.durationType = DurationType.Minute;
            effectDescription.durationParameter = 1;

            return effectDescription;
        }

        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            var rulesetAttacker = attacker.RulesetCharacter;
            var effect = action.ActionParams.RulesetEffect;

            if (rulesetAttacker == null || !IsSummon(effect.SourceDefinition, effect))
            {
                yield break;
            }

            var charisma = AttributeDefinitions.ComputeAbilityScoreModifier(
                rulesetAttacker.TryGetAttributeValue(AttributeDefinitions.Charisma));
            var hitPoints = System.Math.Max(1, WarlockLevel(rulesetAttacker) + charisma);

            foreach (var summon in EffectHelpers.GetSummonedCreatures(effect))
            {
                summon.ReceiveTemporaryHitPoints(
                    hitPoints, DurationType.Minute, 1, TurnOccurenceType.StartOfTurn, rulesetAttacker.Guid);
            }
        }

        private static bool IsSummon(BaseDefinition definition, RulesetEffect effect)
        {
            return definition is SpellDefinition spell && spell.Name.StartsWith("Summon") && IsWarlockSpell(effect);
        }
    }
}
