using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Validators;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Spells;

// Spells from Forgotten Realms: Heroes of Faerun and the D&D Beyond Drops
internal static partial class SpellBuilders
{
    // highest spellcasting ability modifier among the character's repertoires
    private static int GetSpellcastingModifier(RulesetCharacter character)
    {
        return character.SpellRepertoires
            .Select(x => AttributeDefinitions.ComputeAbilityScoreModifier(
                character.TryGetAttributeValue(x.SpellCastingAbility)))
            .Prepend(0)
            .Max();
    }

    #region Spellfire Flare

    internal static SpellDefinition BuildSpellfireFlare()
    {
        const string NAME = "SpellfireFlare";

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.SpellfireFlare, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(1)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    // 60 feet. One blast per target: the extra blasts of a higher slot are extra targets
                    .SetTargetingData(Side.Enemy, RangeType.RangeHit, 12, TargetType.Individuals)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel,
                        additionalTargetsPerIncrement: 1)
                    .SetIgnoreCover()
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeRadiant, 2, DieType.D10))
                    .SetParticleEffectParameters(GuidingBolt)
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Buzzing Bee

    internal static SpellDefinition BuildBuzzingBee()
    {
        const string NAME = "BuzzingBee";

        var abilityCheckAffinity = FeatureDefinitionAbilityCheckAffinityBuilder
            .Create($"AbilityCheckAffinity{NAME}")
            .SetGuiPresentation($"Condition{NAME}", Category.Condition, Gui.NoLocalization)
            .BuildAndSetAffinityGroups(
                CharacterAbilityCheckAffinity.Disadvantage,
                DieType.D1,
                0,
                AbilityCheckGroupOperation.AddDie,
                (AttributeDefinitions.Wisdom, SkillDefinitions.Perception),
                (AttributeDefinitions.Dexterity, SkillDefinitions.Stealth))
            .AddToDB();

        var magicAffinity = FeatureDefinitionMagicAffinityBuilder
            .Create($"MagicAffinity{NAME}")
            .SetGuiPresentation($"Condition{NAME}", Category.Condition, Gui.NoLocalization)
            .SetConcentrationModifiers(ConcentrationAffinity.Disadvantage)
            .AddToDB();

        // Solasta has no per-attacker invisibility rule, so a buzzed target simply can't be (or stay) invisible
        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, GetDefinition<ConditionDefinition>("ConditionHuntersMark"))
            .SetPossessive()
            .SetConditionType(ConditionType.Detrimental)
            .SetCancellingConditions(
                ConditionDefinitions.ConditionInvisible,
                ConditionDefinitions.ConditionInvisibleBase,
                ConditionDefinitions.ConditionInvisibleGreater)
            .SetFeatures(abilityCheckAffinity, magicAffinity)
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.BuzzingBee, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(1)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    // 120 feet
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .SetParticleEffectParameters(Bane)
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Insidious Rhythm

    internal static SpellDefinition BuildInsidiousRhythm()
    {
        const string NAME = "InsidiousRhythm";

        var abilityCheckAffinity = FeatureDefinitionAbilityCheckAffinityBuilder
            .Create($"AbilityCheckAffinity{NAME}")
            .SetGuiPresentation($"Condition{NAME}", Category.Condition, Gui.NoLocalization)
            .BuildAndSetAffinityGroups(CharacterAbilityCheckAffinity.Disadvantage, AttributeDefinitions.Intelligence)
            .AddToDB();

        var magicAffinity = FeatureDefinitionMagicAffinityBuilder
            .Create($"MagicAffinity{NAME}")
            .SetGuiPresentation($"Condition{NAME}", Category.Condition, Gui.NoLocalization)
            .SetConcentrationModifiers(ConcentrationAffinity.Disadvantage)
            .AddToDB();

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, GetDefinition<ConditionDefinition>("ConditionHuntersMark"))
            .SetPossessive()
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(abilityCheckAffinity, magicAffinity)
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.InsidiousRhythm, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEnchantment)
            .SetSpellLevel(1)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    // 120 feet
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 24, TargetType.IndividualsUnique)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel,
                        additionalTargetsPerIncrement: 1)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(condition, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .Build())
                    .SetParticleEffectParameters(Bane)
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Death Armor

    internal static SpellDefinition BuildDeathArmor()
    {
        const string NAME = "DeathArmor";

        var powerRetaliation = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Retaliation")
            .SetGuiPresentation(NAME, Category.Spell, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 2, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeNecrotic, 2, DieType.D4))
                    .SetImpactEffectParameters(VampiricTouch)
                    .Build())
            .AddToDB();

        // marks that the armor already struck this turn
        var conditionUsed = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Used")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetSpecialInterruptions(ConditionInterruption.AnyBattleTurnEnd)
            .AddToDB();

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(FeatureDefinitionDeathSavingThrowAffinitys.DeathSavingThrowAffinityBeaconOfHope)
            .AddToDB();

        condition.AddCustomSubFeatures(new CustomBehaviorDeathArmor(powerRetaliation, conditionUsed));

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.DeathArmor, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolNecromancy)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            // RAW an onyx worth 50+ GP that the spell consumes: a component pouch is enough
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Defense)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .SetParticleEffectParameters(FalseLife)
                    .Build())
            .AddToDB();
    }

    private sealed class CustomBehaviorDeathArmor(
        FeatureDefinitionPower powerRetaliation,
        ConditionDefinition conditionUsed) : IPhysicalAttackFinishedOnMe
    {
        public IEnumerator OnPhysicalAttackFinishedOnMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            if (rollOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                attackMode == null ||
                attackMode.Ranged ||
                attackMode.Thrown)
            {
                yield break;
            }

            var rulesetDefender = defender.RulesetCharacter;

            if (rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                rulesetDefender.HasConditionOfCategoryAndType(AttributeDefinitions.TagEffect, conditionUsed.Name))
            {
                yield break;
            }

            // damage from an effect object like Spiritual Weapon comes from the creature controlling it
            attacker = attacker.GetEffectControllerOrSelf();

            if (attacker == defender ||
                attacker.Side == defender.Side ||
                attacker.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                !defender.IsWithinRange(attacker, 1))
            {
                yield break;
            }

            // cleared by the special interruption at the end of the current turn, so it triggers once per turn
            rulesetDefender.InflictCondition(
                conditionUsed.Name,
                DurationType.Hour,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetDefender.Guid,
                rulesetDefender.CurrentFaction.Name,
                1,
                conditionUsed.Name,
                0,
                0,
                0);

            var usablePower = PowerProvider.Get(powerRetaliation, rulesetDefender);

            defender.MyExecuteActionSpendPower(usablePower, attacker);
        }
    }

    #endregion

    #region Conjure Tools

    internal static SpellDefinition BuildConjureTools()
    {
        const string NAME = "ConjureTools";

        // Solasta has no tool crafting, so the proficiency itself is what the spell grants: one tool set per form
        var tools = new (string name, ToolTypeDefinition tool)[]
        {
            ("ArtisanTools", ToolTypeDefinitions.ArtisanToolSmithToolsType),
            ("DisguiseKit", ToolTypeDefinitions.DisguiseKitType),
            ("EnchantingTools", ToolTypeDefinitions.EnchantingToolType),
            ("HerbalismKit", ToolTypeDefinitions.HerbalismKitType),
            ("PoisonersKit", ToolTypeDefinitions.PoisonersKitType),
            ("ScrollKit", ToolTypeDefinitions.ScrollKitType),
            ("ThievesTools", ToolTypeDefinitions.ThievesToolsType)
        };

        var sprite = Sprites.GetSprite(NAME, Resources.ConjureTools, 128);
        var subSpells = new List<SpellDefinition>();

        foreach (var (name, tool) in tools)
        {
            var proficiency = FeatureDefinitionProficiencyBuilder
                .Create($"Proficiency{NAME}{name}")
                .SetGuiPresentation($"Condition{NAME}{name}", Category.Condition, Gui.NoLocalization)
                .SetProficiencies(ProficiencyType.Tool, tool.Name)
                .AddToDB();

            var condition = ConditionDefinitionBuilder
                .Create($"Condition{NAME}{name}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
                .SetPossessive()
                .SetConditionType(ConditionType.Beneficial)
                .SetFeatures(proficiency)
                .AddToDB();

            subSpells.Add(SpellDefinitionBuilder
                .Create($"{NAME}{name}")
                .SetGuiPresentation(Category.Spell, sprite)
                .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
                .SetSpellLevel(2)
                .SetCastingTime(ActivationTime.Action)
                .SetMaterialComponent(MaterialComponentType.None)
                .SetVerboseComponent(true)
                .SetSomaticComponent(true)
                .SetVocalSpellSameType(VocalSpellSemeType.Buff)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Hour, 8)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                        .SetParticleEffectParameters(Identify)
                        .Build())
                .AddToDB());
        }

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(2)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                // UI Only
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 8)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .SetSubSpells([.. subSpells])
            .AddToDB();
    }

    #endregion

    #region Alustriel's Mooncloak

    internal static SpellDefinition BuildAlustrielsMooncloak()
    {
        const string NAME = "AlustrielsMooncloak";

        // borrow the Light spell's color and visual
        var lightSourceForm = SpellDefinitions.Light.EffectDescription
            .GetFirstFormOfType(EffectForm.EffectFormType.LightSource).LightSourceForm;

        // Half Cover is approximated as +2 AC
        var attributeModifierCover = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifier{NAME}Cover")
            .SetGuiPresentation($"Condition{NAME}", Category.Condition, Gui.NoLocalization)
            .SetModifier(FeatureDefinitionAttributeModifier.AttributeModifierOperation.Additive, AttributeDefinitions.ArmorClass, 2)
            .AddToDB();

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionProtectedFromEnergyCold)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(
                attributeModifierCover,
                FeatureDefinitionDamageAffinitys.DamageAffinityColdResistance,
                FeatureDefinitionDamageAffinitys.DamageAffinityLightningResistance,
                FeatureDefinitionDamageAffinitys.DamageAffinityRadiantResistance)
            .AddToDB();

        var powerRespite = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Respite")
            .SetGuiPresentation(Category.Feature, Sprites.GetSprite(NAME, Resources.AlustrielsMooncloak, 128))
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    // you or an ally within the area
                    .SetTargetingData(Side.Ally, RangeType.Distance, 4, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetHealingForm(HealingComputation.Dice, 0, DieType.D10, 4, false,
                                HealingCap.MaximumHitPoints)
                            .Build())
                    .SetParticleEffectParameters(CureWounds)
                    .Build())
            .AddToDB();

        powerRespite.AddCustomSubFeatures(
            new ModifyEffectDescriptionAddSpellcastingModifier(powerRespite),
            new CustomBehaviorMooncloakRespite());

        var conditionRespite = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Respite")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionProtectedFromEnergyCold)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(powerRespite)
            .AddCustomSubFeatures(
                AddUsablePowersFromCondition.Marker,
                new CustomBehaviorMooncloakLiberation(),
                // Dim Light in the 20-foot Emanation, as a light that follows the caster
                new CustomBehaviorPersonalLight(NAME, 0, 4, lightSourceForm))
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.AlustrielsMooncloak, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(5)
            .SetCastingTime(ActivationTime.Action)
            // RAW a moonstone worth 50+ GP: a component pouch is enough
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Defense)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    // 20-foot Emanation
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Sphere, 4)
                    .SetRecurrentEffect(
                        RecurrentEffect.OnActivation | RecurrentEffect.OnEnter | RecurrentEffect.OnTurnStart)
                    .SetEffectForms(
                        EffectFormBuilder.ConditionForm(condition),
                        EffectFormBuilder.ConditionForm(conditionRespite, ConditionForm.ConditionOperation.Add, true,
                            true))
                    .SetParticleEffectParameters(ProtectionFromEnergyCold)
                    .Build())
            .AddToDB();
    }

    // Liberation: a reaction when the caster fails a save against Frightened, Grappled or Restrained
    private sealed class CustomBehaviorMooncloakLiberation : ITryAlterOutcomeSavingThrow
    {
        private static readonly string[] LiberationConditions = ["Frightened", "Grappled", "Restrained"];

        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            if (savingThrowData.SaveOutcome != RollOutcome.Failure ||
                helper != defender ||
                !helper.CanReact() ||
                savingThrowData.EffectDescription == null ||
                !savingThrowData.EffectDescription.EffectForms.Any(x =>
                    x.FormType == EffectForm.EffectFormType.Condition &&
                    x.ConditionForm.Operation == ConditionForm.ConditionOperation.Add &&
                    x.ConditionForm.ConditionDefinition != null &&
                    LiberationConditions.Any(y => x.ConditionForm.ConditionDefinition.Name.Contains(y))))
            {
                yield break;
            }

            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker ?? helper,
                "AlustrielsMooncloakLiberation",
                "CustomReactionAlustrielsMooncloakLiberationDescription".Formatted(Category.Reaction),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                savingThrowData.SaveOutcomeDelta = Math.Max(0, savingThrowData.SaveOutcomeDelta);
                savingThrowData.SaveOutcome = RollOutcome.Success;

                // Liberation ends the spell
                helper.RulesetCharacter.BreakConcentration();
            }
        }
    }

    private sealed class CustomBehaviorMooncloakRespite : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            // Respite ends the spell immediately
            action.ActingCharacter.RulesetCharacter.BreakConcentration();

            yield break;
        }
    }

    // adds the highest spellcasting ability modifier to the first healing or damage form of the power
    private sealed class ModifyEffectDescriptionAddSpellcastingModifier(BaseDefinition power)
        : IModifyEffectDescription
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
            var modifier = GetSpellcastingModifier(character);
            var healingForm = effectDescription.EffectForms.FirstOrDefault(x => x.FormType == EffectForm.EffectFormType.Healing);

            if (healingForm != null)
            {
                healingForm.HealingForm.BonusHealing = modifier;

                return effectDescription;
            }

            var damageForm = effectDescription.FindFirstDamageForm();

            if (damageForm != null)
            {
                damageForm.BonusDamage = modifier;
            }

            return effectDescription;
        }
    }

    #endregion

    #region Elminster's Effulgent Spheres

    private static readonly (string name, string damageType, FeatureDefinitionDamageAffinity resistance)[]
        EffulgentSphereEnergies =
        [
            ("Acid", DamageTypeAcid, FeatureDefinitionDamageAffinitys.DamageAffinityAcidResistance),
            ("Cold", DamageTypeCold, FeatureDefinitionDamageAffinitys.DamageAffinityColdResistance),
            ("Fire", DamageTypeFire, FeatureDefinitionDamageAffinitys.DamageAffinityFireResistance),
            ("Lightning", DamageTypeLightning, FeatureDefinitionDamageAffinitys.DamageAffinityLightningResistance),
            ("Thunder", DamageTypeThunder, FeatureDefinitionDamageAffinitys.DamageAffinityThunderResistance)
        ];

    internal static SpellDefinition BuildElminstersEffulgentSpheres()
    {
        const string NAME = "ElminstersEffulgentSpheres";

        var sprite = Sprites.GetSprite(NAME, Resources.ElminstersEffulgentSpheres, 128);
        var conditionName = $"Condition{NAME}";
        var powers = new List<FeatureDefinitionPower>();

        foreach (var (energy, damageType, resistance) in EffulgentSphereEnergies)
        {
            // Energy Blast: bonus action ranged spell attack, 120 feet
            var powerBlast = FeatureDefinitionPowerBuilder
                .Create($"Power{NAME}Blast{energy}")
                .SetGuiPresentation(Category.Feature, sprite)
                .SetUsesFixed(ActivationTime.BonusAction)
                .SetUseSpellAttack()
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetTargetingData(Side.Enemy, RangeType.RangeHit, 24, TargetType.IndividualsUnique)
                        .SetEffectForms(EffectFormBuilder.DamageForm(damageType, 3, DieType.D6))
                        .SetParticleEffectParameters(GuidingBolt)
                        .Build())
                .AddToDB();

            // Absorb Energy: resistance to the damage type until the start of the next turn,
            // applied by the reaction below
            ConditionDefinitionBuilder
                .Create($"Condition{NAME}Absorb{energy}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionProtectedFromEnergyCold)
                .SetPossessive()
                .SetConditionType(ConditionType.Beneficial)
                .SetFeatures(resistance)
                .AddToDB();

            powerBlast.AddCustomSubFeatures(
                new ValidatorsValidatePowerUse(character => GetSpheresRemaining(character, conditionName) > 0),
                new CustomBehaviorEffulgentSpheres(conditionName));
            powers.Add(powerBlast);
        }

        var condition = ConditionDefinitionBuilder
            .Create(conditionName)
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionProtectedFromEnergyCold)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetSilent(Silent.WhenAddedOrRemoved)
            // the amount counts the spheres already expended
            .SetAmountOrigin(ConditionDefinition.OriginOfAmount.Fixed)
            .SetFeatures([.. powers])
            .AddCustomSubFeatures(
                AddUsablePowersFromCondition.Marker,
                new CustomBehaviorEffulgentSpheresAbsorb(NAME, conditionName))
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(6)
            .SetCastingTime(ActivationTime.Action)
            // RAW an opal worth 1,000+ GP: a component pouch is enough
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    // one more sphere for every slot level above 6: the slot level is the number of spheres
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .SetParticleEffectParameters(PrismaticSpray)
                    .Build())
            .AddToDB();
    }

    private static int GetSpheresRemaining(RulesetCharacter character, string conditionName)
    {
        return character.TryGetConditionOfCategoryAndType(
            AttributeDefinitions.TagEffect, conditionName, out var activeCondition)
            ? activeCondition.EffectLevel - activeCondition.Amount
            : 0;
    }

    // works like Absorb Elements: a reaction when hit by acid, cold, fire, lightning or thunder damage
    private sealed class CustomBehaviorEffulgentSpheresAbsorb(string spellName, string conditionName) :
        IPhysicalAttackBeforeHitConfirmedOnMe, IMagicEffectBeforeHitConfirmedOnMe
    {
        public IEnumerator OnMagicEffectBeforeHitConfirmedOnMe(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            ActionModifier actionModifier,
            RulesetEffect rulesetEffect,
            List<EffectForm> actualEffectForms,
            bool firstTarget,
            bool criticalHit)
        {
            yield return HandleReaction(battleManager, attacker, defender, actualEffectForms);
        }

        public IEnumerator OnPhysicalAttackBeforeHitConfirmedOnMe(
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
            yield return HandleReaction(battleManager, attacker, defender, actualEffectForms);
        }

        private IEnumerator HandleReaction(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            IEnumerable<EffectForm> actualEffectForms)
        {
            var rulesetDefender = defender.RulesetCharacter;

            if (rulesetDefender == null ||
                !defender.CanReact() ||
                GetSpheresRemaining(rulesetDefender, conditionName) <= 0)
            {
                yield break;
            }

            var energyDamageTypes = actualEffectForms
                .Where(x => x.FormType == EffectForm.EffectFormType.Damage)
                .Select(x => x.DamageForm.DamageType)
                .Distinct()
                .Where(x => EffulgentSphereEnergies.Any(y => y.damageType == x))
                .ToArray();

            if (energyDamageTypes.Length == 0)
            {
                yield break;
            }

            yield return defender.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                "ElminstersEffulgentSpheresAbsorb",
                "CustomReactionElminstersEffulgentSpheresAbsorbDescription".Formatted(
                    Category.Reaction, attacker.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                // the reaction expends one sphere
                if (rulesetDefender.TryGetConditionOfCategoryAndType(
                        AttributeDefinitions.TagEffect, conditionName, out var activeCondition))
                {
                    activeCondition.Amount++;

                    if (activeCondition.EffectLevel - activeCondition.Amount <= 0)
                    {
                        rulesetDefender.RemoveCondition(activeCondition);
                    }
                }

                EffectHelpers.StartVisualEffect(defender, defender, ProtectionFromEnergyCold,
                    EffectHelpers.EffectType.Caster);

                foreach (var damageType in energyDamageTypes)
                {
                    var name = $"Condition{spellName}Absorb{damageType.Substring(6)}";

                    rulesetDefender.InflictCondition(
                        name,
                        DurationType.Round,
                        0,
                        TurnOccurenceType.StartOfTurn,
                        AttributeDefinitions.TagEffect,
                        rulesetDefender.Guid,
                        rulesetDefender.CurrentFaction.Name,
                        1,
                        name,
                        0,
                        0,
                        0);
                }
            }
        }
    }

    private sealed class CustomBehaviorEffulgentSpheres(string conditionName) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;

            if (action.Countered ||
                action.ExecutionFailed ||
                !rulesetCharacter.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionName, out var activeCondition))
            {
                yield break;
            }

            // each use expends one sphere; the spell ends early when none remain
            activeCondition.Amount++;

            if (activeCondition.EffectLevel - activeCondition.Amount <= 0)
            {
                rulesetCharacter.RemoveCondition(activeCondition);
            }
        }
    }

    #endregion

    #region Simbul's Synostodweomer

    internal static SpellDefinition BuildSimbulsSynostodweomer()
    {
        const string NAME = "SimbulsSynostodweomer";

        var conditionBonus = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Bonus")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetAmountOrigin(ConditionDefinition.OriginOfAmount.Fixed)
            .AddToDB();

        conditionBonus.AddCustomSubFeatures(new ModifyDiceRollHitDiceSimbul(conditionBonus));

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .AddToDB();

        condition.AddCustomSubFeatures(new CustomBehaviorSimbulsSynostodweomer(NAME, conditionBonus));

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.SimbulsSynostodweomer, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(7)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .SetParticleEffectParameters(CureWounds)
                    .Build())
            .AddToDB();
    }

    private sealed class ModifyDiceRollHitDiceSimbul(ConditionDefinition conditionBonus) : IModifyDiceRollHitDice
    {
        public void BeforeRoll(
            RulesetCharacterHero __instance,
            ref DieType die,
            ref int modifier,
            ref AdvantageType advantageType,
            ref bool healKindred,
            ref bool isBonus)
        {
            if (__instance.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionBonus.Name, out var activeCondition))
            {
                modifier = activeCondition.Amount;
            }
        }
    }

    private sealed class CustomBehaviorSimbulsSynostodweomer(string spellName, ConditionDefinition conditionBonus)
        : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action.Countered ||
                action.ExecutionFailed ||
                action.ActionParams.activeEffect is not RulesetEffectSpell { SpellRepertoire: not null } effectSpell ||
                effectSpell.SpellDefinition.Name == spellName ||
                effectSpell.EffectLevel <= 0)
            {
                yield break;
            }

            // only characters spend Hit Point Dice
            var hero = action.ActingCharacter.RulesetCharacter.GetOriginalHero();

            if (hero == null)
            {
                yield break;
            }

            var modifier = GetSpellcastingModifier(hero);

            // the roll uses the spellcasting modifier instead of the Constitution one
            hero.InflictCondition(
                conditionBonus.Name,
                DurationType.Round,
                0,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                hero.Guid,
                hero.CurrentFaction.Name,
                1,
                conditionBonus.Name,
                modifier,
                0,
                0);

            var dice = effectSpell.EffectLevel;

            while (dice-- > 0 &&
                   hero.RemainingHitDiceCount() > 0 &&
                   hero.MissingHitPoints > 0)
            {
                hero.RollHitDie();
            }

            if (hero.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionBonus.Name, out var activeCondition))
            {
                hero.RemoveCondition(activeCondition);
            }
        }
    }

    #endregion

    #region Holy Star of Mystra

    internal static SpellDefinition BuildHolyStarOfMystra()
    {
        const string NAME = "HolyStarOfMystra";

        var sprite = Sprites.GetSprite(NAME, Resources.HolyStarOfMystra, 128);
        var powers = new List<FeatureDefinitionPower>();

        foreach (var (energy, damageType) in new[] { ("Force", DamageTypeForce), ("Radiant", DamageTypeRadiant) })
        {
            var power = FeatureDefinitionPowerBuilder
                .Create($"Power{NAME}{energy}")
                .SetGuiPresentation(Category.Feature, sprite)
                .SetUsesFixed(ActivationTime.BonusAction)
                .SetUseSpellAttack()
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        // 120 feet
                        .SetTargetingData(Side.Enemy, RangeType.RangeHit, 24, TargetType.IndividualsUnique)
                        .SetEffectForms(EffectFormBuilder.DamageForm(damageType, 4, DieType.D10))
                        .SetParticleEffectParameters(GuidingBolt)
                        .Build())
                .AddToDB();

            power.AddCustomSubFeatures(new ModifyEffectDescriptionAddSpellcastingModifier(power));
            powers.Add(power);
        }

        // Three-Quarters Cover is approximated as +5 AC
        var attributeModifierCover = FeatureDefinitionAttributeModifierBuilder
            .Create($"AttributeModifier{NAME}Cover")
            .SetGuiPresentation($"Condition{NAME}", Category.Condition, Gui.NoLocalization)
            .SetModifier(FeatureDefinitionAttributeModifier.AttributeModifierOperation.Additive, AttributeDefinitions.ArmorClass, 5)
            .AddToDB();

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures([attributeModifierCover, .. powers])
            .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker, new CustomBehaviorHolyStarDeflect(NAME))
            .AddToDB();

        // borrow the Light spell's color and visual
        var lightSourceForm = SpellDefinitions.Light.EffectDescription
            .GetFirstFormOfType(EffectForm.EffectFormType.LightSource).LightSourceForm;

        // casting the spell already looses the first bolt, so it is a choice of damage type
        SpellDefinition BuildSubSpell(string energy, string damageType)
        {
            var subSpell = SpellDefinitionBuilder
                .Create($"{NAME}{energy}")
                .SetGuiPresentation(Category.Spell, sprite)
                .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
                .SetSpellLevel(8)
                .SetCastingTime(ActivationTime.BonusAction)
                .SetMaterialComponent(MaterialComponentType.None)
                .SetVerboseComponent(true)
                .SetSomaticComponent(true)
                .SetRequiresConcentration(true)
                .SetVocalSpellSameType(VocalSpellSemeType.Attack)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Minute, 1)
                        // 120 feet
                        .SetTargetingData(Side.Enemy, RangeType.RangeHit, 24, TargetType.IndividualsUnique)
                        .SetEffectForms(
                            EffectFormBuilder.DamageForm(damageType, 4, DieType.D10),
                            EffectFormBuilder.ConditionForm(
                                condition, ConditionForm.ConditionOperation.Add, true, true),
                            // Bright Light 5 feet, Dim Light 5 feet more
                            EffectFormBuilder
                                .Create()
                                .SetLightSourceForm(LightSourceType.Basic, 1, 1, lightSourceForm.color,
                                    lightSourceForm.graphicsPrefabReference, true, true)
                                .Build())
                        .SetParticleEffectParameters(GuidingBolt)
                        .Build())
                .AddToDB();

            subSpell.AddCustomSubFeatures(new ModifyEffectDescriptionAddSpellcastingModifier(subSpell));

            return subSpell;
        }

        var spellForce = BuildSubSpell("Force", DamageTypeForce);
        var spellRadiant = BuildSubSpell("Radiant", DamageTypeRadiant);

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(8)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            // UI Only
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Enemy, RangeType.RangeHit, 24, TargetType.IndividualsUnique)
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeForce, 4, DieType.D10))
                    .SetParticleEffectParameters(GuidingBolt)
                    .Build())
            .SetSubSpells(spellForce, spellRadiant)
            .AddToDB();
    }

    // while the mote is present, a spell of level 7 or lower that targeted only you and that you saved against
    // can be turned back on its caster with a reaction
    private sealed class CustomBehaviorHolyStarDeflect(string spellName) : ITryAlterOutcomeSavingThrow
    {
        public IEnumerator OnTryAlterOutcomeSavingThrow(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            GameLocationCharacter helper,
            SavingThrowData savingThrowData,
            bool hasHitVisual)
        {
            if (savingThrowData.SaveOutcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess) ||
                helper != defender ||
                attacker == null ||
                attacker == defender ||
                savingThrowData.SourceDefinition is not SpellDefinition { SpellLevel: > 0 and <= 7 } spell ||
                savingThrowData.EffectDescription is not { } effectDescription ||
                effectDescription.TargetType is not (TargetType.Individuals or TargetType.IndividualsUnique
                    or TargetType.Self) ||
                effectDescription.TargetParameter > 1 ||
                !helper.CanReact())
            {
                yield break;
            }

            var rulesetHelper = helper.RulesetCharacter;

            yield return helper.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                "HolyStarOfMystraDeflect",
                "CustomReactionHolyStarOfMystraDeflectDescription".Formatted(
                    Category.Reaction, spell.FormatTitle(), attacker.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                var actionParams = new CharacterActionParams(helper, ActionDefinitions.Id.CastNoCost)
                {
                    ActionModifiers = { new ActionModifier() }, TargetCharacters = { attacker }
                };

                // the deflected spell is cast by the star's owner, so it uses their save DC
                helper.MyExecuteActionCastNoCost(
                    spell, spell.SpellLevel, actionParams, rulesetHelper.SpellRepertoires.FirstOrDefault());
            }
        }
    }

    #endregion

    #region Blade of Disaster

    internal static SpellDefinition BuildBladeOfDisaster()
    {
        const string NAME = "BladeOfDisaster";

        var sprite = Sprites.GetSprite(NAME, Resources.BladeOfDisaster, 128);

        // the rift works like Spiritual Weapon: a proxy that attacks twice with the caster's spell attack, 10d6 force
        var proxy = EffectProxyDefinitionBuilder
            .Create(EffectProxyDefinitions.ProxyArcaneSword, $"Proxy{NAME}")
            .SetGuiPresentation(Category.Proxy, Gui.NoLocalization, sprite)
            .SetPortrait(sprite)
            .SetActionId(ExtraActionId.ProxyBladeOfDisaster)
            .SetAttackMethod(ProxyAttackMethod.CasterSpellAbility, DamageTypeForce, DieType.D6, 10)
            .SetCanMove(true, true)
            .SetAdditionalFeatures(FeatureDefinitionMoveModes.MoveModeMove12)
            .AddToDB();

        // critical hit on a roll of 18 or higher
        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures()
            .AddCustomSubFeatures(new ModifyAttackCriticalThresholdBladeOfDisaster(proxy))
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(9)
            .SetCastingTime(ActivationTime.BonusAction)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(ArcaneSword.EffectDescription)
                    .SetDurationData(DurationType.Minute, 1)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetSummonEffectProxyForm(proxy)
                            .Build(),
                        EffectFormBuilder.ConditionForm(
                            condition, ConditionForm.ConditionOperation.Add, true, true))
                    .Build())
            .AddCustomSubFeatures(SkipEffectRemovalOnLocationChange.Always)
            .AddToDB();
    }

    private sealed class ModifyAttackCriticalThresholdBladeOfDisaster(EffectProxyDefinition proxy)
        : IModifyAttackCriticalThreshold
    {
        public int GetCriticalThreshold(
            int current, RulesetCharacter me, RulesetCharacter target, BaseDefinition attackMethod)
        {
            return attackMethod == proxy || attackMethod?.Name == proxy.Name ? Math.Min(current, 18) : current;
        }
    }

    #endregion

    #region Dirge

    // the exhaustion levels given by Dirge, which Long Rests do not reduce
    internal const string DirgeExhaustedName = "ConditionDirgeExhausted";

    internal static SpellDefinition BuildDirge()
    {
        const string NAME = "Dirge";

        // shows the emanation around the caster, the same way Spirit Guardians does
        var conditionSelf = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Self")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .CopyParticleReferences(ConditionDefinitions.ConditionSpiritGuardiansSelf)
            .AddToDB();

        // Solasta has a single Exhausted condition, so the 2024 Exhaustion levels are stacked instances of this one:
        // every instance gives -2 to D20 Tests and -5 feet of Speed, up to 6 levels
        var movementAffinityExhausted = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinity{NAME}Exhausted")
            .SetGuiPresentation(DirgeExhaustedName, Category.Condition, Gui.NoLocalization)
            .SetBaseSpeedAdditiveModifier(-1)
            .AddToDB();

        var conditionExhausted = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionExhausted, DirgeExhaustedName)
            .SetOrUpdateGuiPresentation(Category.Condition)
            .SetParentCondition(ConditionDefinitions.ConditionExhausted)
            .SetConditionType(ConditionType.Detrimental)
            // Long Rests don't reduce these levels
            .SetSpecialDuration(DurationType.Permanent)
            .SetFeatures(movementAffinityExhausted)
            .AllowMultipleInstances()
            .AddToDB();

        conditionExhausted.AddCustomSubFeatures(new CustomBehaviorWavesExhaustion(conditionExhausted, 6));

        var movementAffinityWithered = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinity{NAME}Withered")
            .SetGuiPresentation($"Condition{NAME}Withered", Category.Condition, Gui.NoLocalization)
            .SetBaseSpeedMultiplicativeModifier(0.5f)
            .AddToDB();

        // can't regain Hit Points while in the Emanation and Speed halved, until the start of the creature's next turn
        var conditionWithered = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Withered")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionChilledByTouch)
            .SetConditionType(ConditionType.Detrimental)
            .SetSpecialDuration(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
            .SetFeatures(FeatureDefinitionHealingModifiers.HealingModifierChilledByTouch, movementAffinityWithered)
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.Dirge, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEnchantment)
            .SetSpellLevel(6)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetSomaticComponent(false)
            .SetVerboseComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Debuff)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    // 60-foot Emanation; RAW you designate creatures to be unaffected, here the caster's allies are
                    .SetTargetingData(Side.Enemy, RangeType.Self, 0, TargetType.Sphere, 12)
                    .ExcludeCaster()
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetRecurrentEffect(RecurrentEffect.OnEnter | RecurrentEffect.OnTurnEnd)
                    .SetParticleEffectParameters(SpiritGuardians)
                    .SetCasterEffectParameters(HolyAura)
                    .SetImpactEffectParameters(VampiricTouch)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypeNecrotic, 3, DieType.D10)
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.FallProne)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetConditionForm(conditionExhausted, ConditionForm.ConditionOperation.Add)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build(),
                        // RAW only a successful save halves the Speed; here every creature in the Emanation is slowed
                        EffectFormBuilder.ConditionForm(conditionWithered),
                        // shows the emanation around the caster, as Spirit Guardians does
                        EffectFormBuilder.ConditionForm(conditionSelf, ConditionForm.ConditionOperation.Add, true, true))
                    .Build())
            .AddCustomSubFeatures(
                ApplyRecurrentEffectWhenSourceMoves.Mark,
                RecurrentEffectOncePerTurn.Mark)
            .AddToDB();
    }

    #endregion

    #region Doomtide

    // Forgotten Realms - Heroes of Faerun spell: a drifting Sphere of fog, modeled on Cloud Kill's moving zone
    internal static SpellDefinition BuildDoomtide()
    {
        const string NAME = "Doomtide";

        var savingThrowAffinity = FeatureDefinitionSavingThrowAffinityBuilder
            .Create($"SavingThrowAffinity{NAME}")
            .SetGuiPresentation($"Condition{NAME}", Category.Condition, Gui.NoLocalization)
            .SetModifiers(FeatureDefinitionSavingThrowAffinity.ModifierType.RemoveDice, DieType.D6, 1, false,
                AttributeDefinitions.Strength, AttributeDefinitions.Dexterity, AttributeDefinitions.Constitution,
                AttributeDefinitions.Intelligence, AttributeDefinitions.Wisdom, AttributeDefinitions.Charisma)
            .AddToDB();

        // subtracts 1d6 from saving throws until the end of the creature's next turn
        var conditionDoomtide = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBaned)
            .SetConditionType(ConditionType.Detrimental)
            .SetSpecialDuration(DurationType.Round, 1)
            .SetFeatures(savingThrowAffinity)
            .AddToDB();

        // the fog zone (obscuring topology and the 10 feet move away from the caster) comes from Cloud Kill
        var cloudKillForms = CloudKill.EffectDescription.EffectForms.Skip(1).ToArray();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("Doomtide", Properties.Resources.Doomtide, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolConjuration)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(CloudKill.EffectDescription)
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.All, RangeType.Distance, 24, TargetType.Sphere, 4)
                    .SetSavingThrowData(false, AttributeDefinitions.Wisdom, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetRecurrentEffect(
                        RecurrentEffect.OnActivation | RecurrentEffect.OnEnter | RecurrentEffect.OnTurnEnd)
                    .SetEffectForms(
                        [
                            EffectFormBuilder
                                .Create()
                                .SetDamageForm(DamageTypePsychic, 5, DieType.D6)
                                .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                                .Build(),
                            EffectFormBuilder
                                .Create()
                                .SetConditionForm(conditionDoomtide, ConditionForm.ConditionOperation.Add)
                                .HasSavingThrow(EffectSavingThrowType.Negates)
                                .Build(),
                            .. cloudKillForms
                        ])
                    .Build())
            .AddCustomSubFeatures(RecurrentEffectOncePerTurn.Mark)
            .AddToDB();
    }

    #endregion

    #region Spellfire Storm

    // a pillar of spellfire: radiant damage in a 20-foot-radius, 20-foot-high Cylinder, and spells cast from inside it
    // can fail
    internal static SpellDefinition BuildSpellfireStorm()
    {
        const string NAME = "SpellfireStorm";

        var conditionWard = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBaned)
            .SetConditionType(ConditionType.Detrimental)
            .SetSpecialDuration(DurationType.Round, 1)
            .AddToDB();

        var spell = SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite("SpellfireStorm", Properties.Resources.SpellfireStorm, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetRequiresConcentration(true)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    // RAW you designate creatures to be unaffected, here the caster's allies are
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.CylinderWithDiameter, 8, 4)
                    .SetEffectAdvancement(EffectIncrementMethod.PerAdditionalSlotLevel, additionalDicePerIncrement: 1)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetRecurrentEffect(
                        RecurrentEffect.OnActivation | RecurrentEffect.OnEnter | RecurrentEffect.OnTurnStart |
                        RecurrentEffect.OnTurnEnd)
                    .SetParticleEffectParameters(SpiritGuardians)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypeRadiant, 4, DieType.D10)
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetTopologyForm(TopologyForm.Type.DangerousZone, true)
                            .Build(),
                        EffectFormBuilder.ConditionForm(conditionWard))
                    .Build())
            .AddCustomSubFeatures(RecurrentEffectOncePerTurn.Mark)
            .AddToDB();

        conditionWard.AddCustomSubFeatures(new MagicEffectInitiatedByMeSpellfireStorm(conditionWard, spell));

        return spell;
    }

    // whenever a creature in the Cylinder casts a spell, it makes a Constitution saving throw or the spell fails
    private sealed class MagicEffectInitiatedByMeSpellfireStorm(ConditionDefinition conditionWard, SpellDefinition storm)
        : IMagicEffectInitiatedByMe
    {
        public IEnumerator OnMagicEffectInitiatedByMe(
            CharacterAction action,
            RulesetEffect activeEffect,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (activeEffect is not RulesetEffectSpell rulesetEffectSpell ||
                rulesetEffectSpell.SpellDefinition == storm)
            {
                yield break;
            }

            var rulesetCharacter = attacker.RulesetCharacter;

            if (!rulesetCharacter.TryGetConditionOfCategoryAndType(
                    AttributeDefinitions.TagEffect, conditionWard.Name, out var activeCondition))
            {
                yield break;
            }

            var rulesetCaster = EffectHelpers.GetCharacterByGuid(activeCondition.SourceGuid);
            var saveDc = rulesetCaster?.SpellRepertoires
                .Where(x => x.HasKnowledgeOfSpell(storm))
                .Select(x => x.SaveDC)
                .DefaultIfEmpty(13)
                .Max() ?? 13;
            var constitutionModifier = AttributeDefinitions.ComputeAbilityScoreModifier(
                rulesetCharacter.TryGetAttributeValue(AttributeDefinitions.Constitution));

            rulesetCharacter.RollSavingThrow(
                0,
                AttributeDefinitions.Constitution,
                null,
                new List<TrendInfo>(),
                new List<TrendInfo>(),
                constitutionModifier,
                saveDc,
                true,
                out var outcome,
                out _);

            if (outcome is not (RollOutcome.Failure or RollOutcome.CriticalFailure))
            {
                yield break;
            }

            action.Countered = true;

            // the slot of the failed spell isn't expended
            if (rulesetEffectSpell.SlotLevel > 0 &&
                rulesetEffectSpell.OriginItem == null &&
                rulesetEffectSpell.SpellRepertoire != null)
            {
                rulesetEffectSpell.SpellRepertoire.RecoverMissingSlots(
                    new Dictionary<int, int> { { rulesetEffectSpell.SlotLevel, 1 } });
            }
        }
    }

    #endregion
}
