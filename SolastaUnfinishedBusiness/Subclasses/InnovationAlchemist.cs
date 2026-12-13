using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Validators;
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
using static FeatureDefinitionAttributeModifier;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Subclasses;

// 2024 Artificer Alchemist (Eberron: Forge of the Artificer)
[UsedImplicitly]
public sealed class InnovationAlchemist : AbstractSubclass
{
    private const string Name = "InnovationAlchemist";

    private static readonly string[] AlchemicalDamageTypes = [DamageTypeAcid, DamageTypeFire, DamageTypePoison];

    private static FeatureDefinitionPower _powerElixirPool;

    // an Artificer spell is on the Artificer spell list or granted by the Alchemist
    private static bool IsArtificerSpell(SpellDefinition spell)
    {
        return InventorClass.SpellList.ContainsSpell(spell) ||
               (_autoPreparedSpells != null &&
                _autoPreparedSpells.AutoPreparedSpellsGroups.Any(x => x.SpellsList.Contains(spell)));
    }

    private static FeatureDefinitionAutoPreparedSpells _autoPreparedSpells;

    public InnovationAlchemist()
    {
        //
        // LEVEL 03
        //

        // Alchemist Spells (Gaseous Form does not exist in the game and has no equivalent: skipped)

        var autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation(Category.Feature)
            .SetSpellcastingClass(InventorClass.Class)
            .SetAutoTag("InventorAlchemist")
            .AddPreparedSpellGroup(3, HealingWord, SpellsContext.RayOfSickness)
            .AddPreparedSpellGroup(5, FlamingSphere, AcidArrow)
            .AddPreparedSpellGroup(9, MassHealingWord)
            .AddPreparedSpellGroup(13, DeathWard, SpellsContext.VitriolicSphere)
            .AddPreparedSpellGroup(17, CloudKill, RaiseDead)
            .AddToDB();

        _autoPreparedSpells = autoPreparedSpells;

        // Tools of the Trade (Alchemist's Supplies do not exist in the game: only the Herbalism Kit)

        var proficiencyToolsOfTheTrade = FeatureDefinitionProficiencyBuilder
            .Create($"Proficiency{Name}ToolsOfTheTrade")
            .SetGuiPresentation(Category.Feature)
            .SetProficiencies(ProficiencyType.ToolOrExpertise, ToolTypeDefinitions.HerbalismKitType.Name)
            .AddToDB();

        // Experimental Elixir

        var featureSetExperimentalElixir = BuildExperimentalElixir();

        //
        // LEVEL 05
        //

        var featureAlchemicalSavant = FeatureDefinitionBuilder
            .Create($"Feature{Name}AlchemicalSavant")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new ModifyEffectDescriptionAlchemicalSavant())
            .AddToDB();

        //
        // LEVEL 09
        //

        var powerRestorativeReagents = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}RestorativeReagents")
            .SetGuiPresentation(Category.Feature, LesserRestoration)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest, 1, 0)
            .SetEffectDescription(EffectDescriptionBuilder.Create(LesserRestoration).Build())
            .AddToDB();

        powerRestorativeReagents.AddCustomSubFeatures(
            // required as in a feature set
            ClassHolder.Inventor,
            HasModifiedUses.Marker,
            new IntelligenceModifierPool(powerRestorativeReagents));

        var featureSetRestorativeReagents = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}RestorativeReagents")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerRestorativeReagents)
            .AddToDB();

        //
        // LEVEL 15
        //

        // Chemical Mastery: Conjured Cauldron casts Tasha's Bubbling Cauldron without a slot, once per long rest
        var powerConjuredCauldron = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ConjuredCauldron")
            .SetGuiPresentation(Category.Feature, SpellsContext.TashasBubblingCauldron)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest)
            .SetEffectDescription(EffectDescriptionBuilder.Create(SpellsContext.TashasBubblingCauldron).Build())
            .AddCustomSubFeatures(
                // required as in a feature set
                ClassHolder.Inventor)
            .AddToDB();

        var featureAlchemicalEruption = FeatureDefinitionBuilder
            .Create($"Feature{Name}AlchemicalEruption")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        featureAlchemicalEruption.AddCustomSubFeatures(new MagicEffectBeforeHitConfirmedOnEnemyAlchemicalEruption(
            featureAlchemicalEruption));

        var featureSetChemicalMastery = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ChemicalMastery")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                featureAlchemicalEruption,
                powerConjuredCauldron,
                FeatureDefinitionDamageAffinitys.DamageAffinityAcidResistance,
                FeatureDefinitionDamageAffinitys.DamageAffinityPoisonResistance,
                FeatureDefinitionConditionAffinitys.ConditionAffinityPoisonImmunity)
            .AddToDB();

        //
        // MAIN
        //

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.InnovationAlchemist, 256))
            .AddFeaturesAtLevel(3, autoPreparedSpells, proficiencyToolsOfTheTrade, featureSetExperimentalElixir)
            .AddFeaturesAtLevel(5, featureAlchemicalSavant)
            .AddFeaturesAtLevel(9, featureSetRestorativeReagents)
            .AddFeaturesAtLevel(15, featureSetChemicalMastery)
            .AddToDB();
    }

    internal override CharacterSubclassDefinition Subclass { get; }
    internal override CharacterClassDefinition Klass => InventorClass.Class;
    internal override FeatureDefinitionSubclassChoice SubclassChoice => InventorClass.SubclassChoice;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static int InventorLevel(RulesetCharacter character)
    {
        return (character?.GetOriginalHero() ?? character)?.GetClassLevel(InventorClass.Class) ?? 0;
    }

    private static int IntelligenceModifier(RulesetCharacter character)
    {
        var hero = character?.GetOriginalHero() ?? character;

        return hero == null
            ? 0
            : AttributeDefinitions.ComputeAbilityScoreModifier(
                hero.TryGetAttributeValue(AttributeDefinitions.Intelligence));
    }

    //
    // Experimental Elixir: two elixirs per Long Rest (three at level 5, four at level 9, five at level 15). The
    // elixir effect is chosen instead of rolled, and the extra elixirs made with a spell slot are a power that
    // spends a slot to regain one use
    //

    private static FeatureDefinitionFeatureSet BuildExperimentalElixir()
    {
        // each use creates an elixir whose effect is rolled on the Experimental Elixir table (1d6), choosing the
        // effect on a 6, and gives it to the creature touched
        _powerElixirPool = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ExperimentalElixir")
            .SetGuiPresentation(Category.Feature, Heal)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest, 1, 0)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .Build())
            .AddToDB();

        _powerElixirPool.AddCustomSubFeatures(
            // required as in a feature set
            ClassHolder.Inventor,
            HasModifiedUses.Marker,
            new ElixirPoolAmount(_powerElixirPool),
            new PowerOrSpellFinishedByMeElixir(true));

        var sprite = Heal;

        // Healing: 2d8 + Intelligence modifier, 3d8 at level 9 and 4d8 at level 15
        var powerHealing = BuildElixirPower(
            "Healing",
            sprite,
            EffectFormBuilder
                .Create()
                .SetHealingForm(HealingComputation.Dice, 0, DieType.D8, 2, false, HealingCap.MaximumHitPoints)
                .Build());

        // Swiftness: +10 feet of Speed for 1 hour (15 feet at level 9 and 20 feet at level 15)
        var swiftness = BuildTiered(
            "Swiftness",
            ConditionDefinitions.ConditionHasted,
            tier => FeatureDefinitionMovementAffinityBuilder
                .Create($"MovementAffinity{Name}Swiftness{tier}")
                .SetGuiPresentation($"Condition{Name}Swiftness", Category.Condition, Gui.NoLocalization)
                .SetBaseSpeedAdditiveModifier(tier + 1)
                .AddToDB());

        var powerSwiftness = BuildElixirPower(
            "Swiftness",
            Haste,
            EffectFormBuilder.ConditionForm(swiftness[0]));

        // Resilience: +1 bonus to AC for 10 minutes (1 hour at level 9 and 8 hours at level 15)
        var resilience = ConditionDefinitionBuilder
            .Create($"Condition{Name}Resilience")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionAttributeModifierBuilder
                    .Create($"AttributeModifier{Name}Resilience")
                    .SetGuiPresentation($"Condition{Name}Resilience", Category.Condition, Gui.NoLocalization)
                    .SetModifier(AttributeModifierOperation.Additive, AttributeDefinitions.ArmorClass, 1)
                    .AddToDB())
            .AddToDB();

        var powerResilience = BuildElixirPower(
            "Resilience",
            ShieldOfFaith,
            EffectFormBuilder.ConditionForm(resilience));

        // Boldness: 1d4 to attack rolls and saving throws for 1 minute (10 minutes at level 9 and 1 hour at level 15)
        var powerBoldness = BuildElixirPower(
            "Boldness",
            Bless,
            EffectFormBuilder.ConditionForm(ConditionDefinitions.ConditionBlessed));

        // Flight: Fly Speed of 10 feet for 10 minutes (20 feet at level 9 and 30 feet at level 15)
        var flight = BuildTiered(
            "Flight",
            ConditionDefinitions.ConditionFlying,
            tier => (tier switch
            {
                0 => FeatureDefinitionMoveModes.MoveModeFly2,
                1 => FeatureDefinitionMoveModes.MoveModeFly4,
                _ => FeatureDefinitionMoveModes.MoveModeFly6
            }));

        var powerFlight = BuildElixirPower(
            "Flight",
            Fly,
            EffectFormBuilder.ConditionForm(flight[0]));

        // tiers are applied by level
        powerHealing.AddCustomSubFeatures(new ModifyEffectDescriptionElixir("Healing", null));
        powerSwiftness.AddCustomSubFeatures(new ModifyEffectDescriptionElixir("Swiftness", swiftness));
        powerResilience.AddCustomSubFeatures(new ModifyEffectDescriptionElixir("Resilience", null));
        powerBoldness.AddCustomSubFeatures(new ModifyEffectDescriptionElixir("Boldness", null));
        powerFlight.AddCustomSubFeatures(new ModifyEffectDescriptionElixir("Flight", flight));

        _elixirPowers = [powerHealing, powerSwiftness, powerResilience, powerBoldness, powerFlight];

        // Creating Additional Elixirs: expend a spell slot to create another elixir, choosing its effect
        var powerAdditionalElixir = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}AdditionalElixir")
            .SetGuiPresentation(Category.Feature, Heal)
            .SetUsesFixed(ActivationTime.Action)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .Build())
            .AddCustomSubFeatures(
                // required as in a feature set
                ClassHolder.Inventor,
                new ValidatorsValidatePowerUse(c => LowestSlot(c) > 0),
                new PowerOrSpellFinishedByMeElixir(false))
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ExperimentalElixir")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(_powerElixirPool, powerAdditionalElixir)
            .AddToDB();
    }

    private static FeatureDefinitionPower[] _elixirPowers;

    // the effect of an elixir, applied to the creature that drinks it
    private static FeatureDefinitionPower BuildElixirPower(
        string effect, BaseDefinition icon, EffectForm form)
    {
        return FeatureDefinitionPowerBuilder
            .Create($"Power{Name}Elixir{effect}")
            .SetGuiPresentation(Category.Feature, icon, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .SetEffectForms(form)
                    .Build())
            .AddToDB();
    }

    // the three versions of a condition (levels 3, 9 and 15)
    private static ConditionDefinition[] BuildTiered(
        string effect, ConditionDefinition iconCondition, System.Func<int, FeatureDefinition> featureByTier)
    {
        var conditions = new ConditionDefinition[3];

        for (var tier = 0; tier < 3; tier++)
        {
            conditions[tier] = ConditionDefinitionBuilder
                .Create($"Condition{Name}{effect}{tier}")
                .SetGuiPresentation($"Condition{Name}{effect}", Category.Condition, iconCondition)
                .SetPossessive()
                .SetFeatures(featureByTier(tier))
                .AddToDB();
        }

        return conditions;
    }

    private static int LowestSlot(RulesetCharacter character)
    {
        var repertoire = character.GetClassSpellRepertoire(InventorClass.Class);

        if (repertoire == null)
        {
            return 0;
        }

        for (var level = 1; level <= repertoire.MaxSpellLevelOfSpellCastingLevel; level++)
        {
            repertoire.GetSlotsNumber(level, out var remaining, out _);

            if (remaining > 0)
            {
                return level;
            }
        }

        return 0;
    }

    private sealed class ElixirPoolAmount(FeatureDefinitionPower pool) : IModifyPowerPoolAmount
    {
        public FeatureDefinitionPower PowerPool => pool;

        public int PoolChangeAmount(RulesetCharacter character)
        {
            var level = InventorLevel(character);

            return level >= 15 ? 5 : level >= 9 ? 4 : level >= 5 ? 3 : 2;
        }
    }

    private sealed class IntelligenceModifierPool(FeatureDefinitionPower pool) : IModifyPowerPoolAmount
    {
        public FeatureDefinitionPower PowerPool => pool;

        public int PoolChangeAmount(RulesetCharacter character)
        {
            return System.Math.Max(1, IntelligenceModifier(character));
        }
    }

    private sealed class PowerOrSpellFinishedByMeElixir(bool random) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var caster = action.ActingCharacter;
            var rulesetCaster = caster.RulesetCharacter;
            var target = action.ActionParams.TargetCharacters.FirstOrDefault() ?? caster;

            if (!random)
            {
                // the extra elixir costs a spell slot
                var repertoire = rulesetCaster.GetClassSpellRepertoire(InventorClass.Class);
                var level = LowestSlot(rulesetCaster);

                if (repertoire == null || level == 0)
                {
                    yield break;
                }

                repertoire.SpendSpellSlot(level);
            }

            // Experimental Elixir table: 1d6, a 6 lets you choose the effect
            var index = -1;

            if (random)
            {
                var roll = rulesetCaster.RollDie(DieType.D6, RollContext.None, false, AdvantageType.None, out _, out _);

                if (roll < 6)
                {
                    index = roll - 1;
                }
            }

            if (index < 0)
            {
                var chosen = -1;
                var labels = new[] { "Healing", "Swiftness", "Resilience", "Boldness", "Flight" };

                yield return caster.MyReactToSelectOption(
                    caster,
                    "AlchemistElixir",
                    "CustomReactionAlchemistElixirDescription".Localized(Category.Reaction),
                    labels.Select(x => (Gui.Localize($"Feature/&Power{Name}Elixir{x}Title"), true)).ToList(),
                    option => chosen = option);

                if (chosen < 0)
                {
                    // the elixir is not wasted: Healing is the default
                    chosen = 0;
                }

                index = chosen;
            }

            var power = _elixirPowers[index];

            caster.MyExecuteActionPowerNoCost(PowerProvider.Get(power, rulesetCaster), target);
        }
    }

    // applies the elixir tier of the Artificer level
    private sealed class ModifyEffectDescriptionElixir(string effect, ConditionDefinition[] tiers)
        : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition.Name == $"Power{Name}Elixir{effect}";
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            var level = InventorLevel(character);
            var tier = level >= 15 ? 2 : level >= 9 ? 1 : 0;

            switch (effect)
            {
                case "Healing":
                    foreach (var form in effectDescription.EffectForms.Where(x =>
                                 x.FormType == EffectForm.EffectFormType.Healing))
                    {
                        form.HealingForm.DiceNumber = 2 + tier;
                        form.HealingForm.BonusHealing = IntelligenceModifier(character);
                    }

                    effectDescription.durationType = DurationType.Instantaneous;

                    break;

                case "Swiftness":
                case "Flight":
                    foreach (var form in effectDescription.EffectForms.Where(x =>
                                 x.FormType == EffectForm.EffectFormType.Condition))
                    {
                        form.ConditionForm.ConditionDefinition = tiers[tier];
                    }

                    effectDescription.durationType = effect == "Flight" ? DurationType.Minute : DurationType.Hour;
                    effectDescription.durationParameter = effect == "Flight" ? 10 : 1;

                    break;

                case "Resilience":
                    effectDescription.durationType = tier == 0 ? DurationType.Minute : DurationType.Hour;
                    effectDescription.durationParameter = tier == 0 ? 10 : tier == 1 ? 1 : 8;

                    break;

                case "Boldness":
                    effectDescription.durationType = tier == 2 ? DurationType.Hour : DurationType.Minute;
                    effectDescription.durationParameter = tier == 0 ? 1 : tier == 1 ? 10 : 1;

                    break;
            }

            return effectDescription;
        }
    }

    //
    // Alchemical Savant: a bonus equal to your Intelligence modifier (minimum +1) to one roll of the spell that
    // restores Hit Points or deals Acid, Fire or Poison damage. Alchemist's Supplies do not exist in the game, so the
    // spell does not need a focus
    //

    private sealed class ModifyEffectDescriptionAlchemicalSavant : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            return definition is SpellDefinition spell &&
                   IsArtificerSpell(spell) &&
                   character?.GetOriginalHero() is { } hero &&
                   hero.GetSubclassLevel(InventorClass.Class, Name) >= 5;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            if (rulesetEffect is RulesetEffectSpell spell &&
                spell.SpellRepertoire?.SpellCastingClass != InventorClass.Class)
            {
                return effectDescription;
            }

            var bonus = System.Math.Max(1, IntelligenceModifier(character));
            var form = effectDescription.EffectForms.FirstOrDefault(x =>
                x.FormType == EffectForm.EffectFormType.Healing ||
                x is { FormType: EffectForm.EffectFormType.Damage } &&
                AlchemicalDamageTypes.Contains(x.DamageForm.DamageType));

            if (form == null)
            {
                return effectDescription;
            }

            if (form.FormType == EffectForm.EffectFormType.Healing)
            {
                form.HealingForm.BonusHealing += bonus;
            }
            else
            {
                form.DamageForm.BonusDamage += bonus;
            }

            return effectDescription;
        }
    }

    //
    // Alchemical Eruption: when you cast an Artificer spell that deals Acid, Fire or Poison damage to a target,
    // you can also deal 2d8 Force damage to that target, once on each of your turns
    //

    private sealed class MagicEffectBeforeHitConfirmedOnEnemyAlchemicalEruption(FeatureDefinition feature)
        : IMagicEffectBeforeHitConfirmedOnEnemy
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
            if (rulesetEffect is not RulesetEffectSpell spell ||
                spell.SpellRepertoire?.SpellCastingClass != InventorClass.Class ||
                !IsArtificerSpell(spell.SpellDefinition) ||
                !attacker.OncePerTurnIsValid(feature.Name) ||
                !actualEffectForms.Any(x =>
                    x.FormType == EffectForm.EffectFormType.Damage &&
                    AlchemicalDamageTypes.Contains(x.DamageForm.DamageType)))
            {
                yield break;
            }

            attacker.SetSpecialFeatureUses(feature.Name, 1);
            attacker.RulesetCharacter.LogCharacterUsedFeature(feature);
            actualEffectForms.Add(
                EffectFormBuilder
                    .Create()
                    .SetDamageForm(DamageTypeForce, 2, DieType.D8)
                    .Build());
        }
    }
}
