using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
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

            rulesetDefender.InflictCondition(
                conditionUsed.Name,
                DurationType.Round,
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
            .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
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
    private sealed class ModifyEffectDescriptionAddSpellcastingModifier(FeatureDefinitionPower power)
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

            // Absorb Energy: resistance to the damage type until the start of the next turn
            var conditionAbsorb = ConditionDefinitionBuilder
                .Create($"Condition{NAME}Absorb{energy}")
                .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionProtectedFromEnergyCold)
                .SetPossessive()
                .SetConditionType(ConditionType.Beneficial)
                .SetFeatures(resistance)
                .AddToDB();

            var powerAbsorb = FeatureDefinitionPowerBuilder
                .Create($"Power{NAME}Absorb{energy}")
                .SetGuiPresentation(Category.Feature, sprite)
                // RAW a Reaction when you take the damage: Solasta can't time it, so it costs no action
                .SetUsesFixed(ActivationTime.NoCost)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.Round, 1, TurnOccurenceType.StartOfTurn)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .SetEffectForms(EffectFormBuilder.ConditionForm(conditionAbsorb))
                        .SetParticleEffectParameters(ProtectionFromEnergyCold)
                        .Build())
                .AddToDB();

            foreach (var power in new[] { powerBlast, powerAbsorb })
            {
                power.AddCustomSubFeatures(
                    new ValidatorsValidatePowerUse(character => GetSpheresRemaining(character, conditionName) > 0),
                    new CustomBehaviorEffulgentSpheres(conditionName));
                powers.Add(power);
            }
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
            .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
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
            .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
            .AddToDB();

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
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .SetParticleEffectParameters(Daylight)
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Blade of Disaster

    internal static SpellDefinition BuildBladeOfDisaster()
    {
        const string NAME = "BladeOfDisaster";

        var sprite = Sprites.GetSprite(NAME, Resources.BladeOfDisaster, 128);

        // later turns: the rift moves up to 60 feet and strikes again, so it can reach about 65 feet
        var powerStrike = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Strike")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetUseSpellAttack()
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.RangeHit, 13, TargetType.Individuals, 2)
                    .SetEffectForms(EffectFormBuilder.DamageForm(DamageTypeForce, 10, DieType.D6))
                    .SetParticleEffectParameters(FingerOfDeath)
                    .Build())
            .AddToDB();

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(powerStrike)
            .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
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
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    // 60 feet, plus the 5 feet around the rift: up to two melee spell attacks right away
                    .SetTargetingData(Side.Enemy, RangeType.RangeHit, 13, TargetType.Individuals, 2)
                    .SetEffectForms(
                        EffectFormBuilder.DamageForm(DamageTypeForce, 10, DieType.D6),
                        EffectFormBuilder.ConditionForm(condition, ConditionForm.ConditionOperation.Add, true, true))
                    .SetParticleEffectParameters(FingerOfDeath)
                    .Build())
            .AddToDB();
    }

    #endregion
}
