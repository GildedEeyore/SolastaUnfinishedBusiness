using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Subclasses;
using SolastaUnfinishedBusiness.Validators;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// 2024 Druid circle features
internal static class SubclassEditionDruid
{
    private static readonly ValidatorsValidatePowerUse WildShaped =
        new(ValidatorsCharacter.HasAnyOfConditions(ConditionDefinitions.ConditionWildShapeSubstituteForm.Name));

    // 2024 Circle of the Moon spells: they can be cast while in a Wild Shape form. Returns null when the character is not
    // a wild shaped 2024 Moon druid (the 2014 rule, or any other character, is left to the other patches)
    internal static HashSet<SpellDefinition> GetWildShapeCastableSpells(RulesetCharacter character)
    {
        if (character is not { IsSubstitute: true } ||
            character.OriginalFormCharacter is not RulesetCharacterHero hero ||
            hero == character ||
            !hero.classesAndLevels.ContainsKey(CharacterClassDefinitions.Druid))
        {
            return null;
        }

        var features = new List<FeatureDefinition>();

        hero.EnumerateFeaturesToBrowse<FeatureDefinitionAutoPreparedSpells>(features);

        var result = new HashSet<SpellDefinition>();

        foreach (var feature in features.OfType<FeatureDefinitionAutoPreparedSpells>()
                     .Where(x => x.Name.StartsWith("AutoPreparedSpellsCircleOfTheNight") && x.Name.EndsWith("2024")))
        {
            foreach (var group in feature.AutoPreparedSpellsGroups)
            {
                foreach (var spell in group.SpellsList)
                {
                    result.Add(spell);
                }
            }
        }

        // the Starry Wisp cantrip granted by the circle
        hero.EnumerateFeaturesToBrowse<FeatureDefinitionBonusCantrips>(features);

        foreach (var feature in features.OfType<FeatureDefinitionBonusCantrips>()
                     .Where(x => x.Name == "BonusCantripsCircleOfTheNightStarryWisp2024"))
        {
            foreach (var spell in feature.BonusCantrips)
            {
                result.Add(spell);
            }
        }

        return result.Count == 0 ? null : result;
    }

    //
    // Moon: Circle Forms (2024): Temporary Hit Points equal to three times your Druid level when you assume a Wild
    // Shape form. The Armor Class and Challenge Rating parts are not supported
    //

    internal static FeatureDefinition BuildCircleForms()
    {
        var condition = ConditionDefinitionBuilder
            .Create("ConditionCircleOfTheNightCircleForms2024")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        condition.AddCustomSubFeatures(new CircleFormsArmorClass());

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureCircleOfTheNightCircleForms2024")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                FeatureDefinitionBuilder
                    .Create("FeatureCircleOfTheNightCircleFormsTemporaryHitPoints2024")
                    .SetGuiPresentationNoContent(true)
                    .AddCustomSubFeatures(new CircleFormsTemporaryHitPoints())
                    .AddToDB(),
                BuildWildShapeAffinity("CircleForms", condition))
            .AddToDB();
    }

    // the wild shape form is a creature of the summoner: conditions added through a summoning affinity apply to it
    private static FeatureDefinition BuildWildShapeAffinity(string name, ConditionDefinition condition)
    {
        return FeatureDefinitionSummoningAffinityBuilder
            .Create($"SummoningAffinityCircleOfTheNight{name}2024")
            .SetGuiPresentationNoContent(true)
            .SetRequiredMonsterTag(TagsDefinitions.CreatureTagWildShape)
            .SetAddedConditions(condition)
            .AddToDB();
    }

    // Armor Class equals 13 plus your Wisdom modifier if that is higher than the Armor Class of the form
    private sealed class CircleFormsArmorClass : IModifyAC
    {
        public void ModifyAC(
            RulesetCharacter owner,
            bool callRefresh,
            bool dryRun,
            FeatureDefinition dryRunFeature,
            RulesetAttribute armorClass)
        {
            if (!SubclassEditionContext.Uses2024)
            {
                return;
            }

            var hero = owner.GetOriginalHero();

            if (hero == null || hero.GetSubclassLevel(CharacterClassDefinitions.Druid, "CircleOfTheNight") == 0)
            {
                return;
            }

            var value = 13 + AttributeDefinitions.ComputeAbilityScoreModifier(
                hero.TryGetAttributeValue(AttributeDefinitions.Wisdom));

            armorClass.AddModifier(RulesetAttributeModifier.BuildAttributeModifier(
                FeatureDefinitionAttributeModifier.AttributeModifierOperation.ForceIfBetter,
                value, AttributeDefinitions.TagEffect));
        }
    }

    internal sealed class CircleFormsTemporaryHitPoints : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition power)
        {
            var rulesetCharacter = action.ActingCharacter.RulesetCharacter;
            var levels = rulesetCharacter?.GetSubclassLevel(CharacterClassDefinitions.Druid, "CircleOfTheNight") ?? 0;

            if (levels == 0 || !SubclassEditionContext.Uses2024)
            {
                yield break;
            }

            rulesetCharacter.ReceiveTemporaryHitPoints(
                levels * 3, DurationType.UntilLongRest, 0, TurnOccurenceType.StartOfTurn, rulesetCharacter.Guid);
        }
    }

    //
    // Moon: Improved Circle Forms (2024): in a Wild Shape form you add your Wisdom modifier to Constitution saving
    // throws, and each attack can deal its normal damage type or Radiant damage (Lunar Radiance, a toggle)
    //

    internal static FeatureDefinition BuildImprovedCircleForms()
    {
        var actionAffinity = FeatureDefinitionActionAffinityBuilder
            .Create(FeatureDefinitionActionAffinitys.ActionAffinitySorcererMetamagicToggle,
                "ActionAffinityCircleOfTheNightLunarRadianceToggle")
            .SetGuiPresentationNoContent(true)
            .SetAuthorizedActions((ActionDefinitions.Id)ExtraActionId.LunarRadianceToggle)
            .AddToDB();

        var condition = ConditionDefinitionBuilder
            .Create("ConditionCircleOfTheNightImprovedCircleForms2024")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(actionAffinity)
            .AddToDB();

        var radiance = new LunarRadiance();

        condition.AddCustomSubFeatures(new ImprovedCircleFormsSavingThrow(), radiance);

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureCircleOfTheNightImprovedCircleForms2024")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(BuildWildShapeAffinity("ImprovedCircleForms", condition))
            .AddToDB();
    }

    private sealed class LunarRadiance : IModifyAttackActionModifier, IModifyWeaponAttackMode
    {
        private static void MakeRadiant(RulesetCharacter character, RulesetAttackMode attackMode)
        {
            var hero = character.GetOriginalHero();
            var id = (ActionDefinitions.Id)ExtraActionId.LunarRadianceToggle;

            if (attackMode?.EffectDescription == null ||
                !(character.IsToggleEnabled(id) || (hero?.IsToggleEnabled(id) ?? false)))
            {
                return;
            }

            // work on a copy so the damage type of the monster definition is never changed
            var effectDescription = new EffectDescription();

            effectDescription.Copy(attackMode.EffectDescription);

            foreach (var damageForm in effectDescription.EffectForms
                         .Where(x => x.FormType == EffectForm.EffectFormType.Damage)
                         .Select(x => x.DamageForm)
                         .Where(x => x.DamageType is DamageTypeBludgeoning or DamageTypePiercing or DamageTypeSlashing))
            {
                damageForm.damageType = DamageTypeRadiant;
            }

            attackMode.effectDescription = effectDescription;
        }

        public void OnAttackComputeModifier(
            RulesetCharacter myself,
            RulesetCharacter defender,
            BattleDefinitions.AttackProximity attackProximity,
            RulesetAttackMode attackMode,
            string effectName,
            ref ActionModifier attackModifier)
        {
            MakeRadiant(myself, attackMode);
        }

        public void ModifyWeaponAttackMode(
            RulesetCharacter character,
            RulesetAttackMode attackMode,
            RulesetItem weapon,
            bool canAddAbilityDamageBonus)
        {
            MakeRadiant(character, attackMode);
        }
    }

    private sealed class ImprovedCircleFormsSavingThrow : IRollSavingThrowInitiated
    {
        public void OnSavingThrowInitiated(
            RulesetActor rulesetActorCaster,
            RulesetActor rulesetActorDefender,
            ref int saveBonus,
            ref string abilityScoreName,
            BaseDefinition sourceDefinition,
            System.Collections.Generic.List<TrendInfo> modifierTrends,
            System.Collections.Generic.List<TrendInfo> advantageTrends,
            ref int rollModifier,
            ref int saveDC,
            ref bool hasHitVisual,
            RollOutcome outcome,
            int outcomeDelta,
            System.Collections.Generic.List<EffectForm> effectForms)
        {
            if (abilityScoreName != AttributeDefinitions.Constitution ||
                rulesetActorDefender is not RulesetCharacter defender)
            {
                return;
            }

            var hero = defender.GetOriginalHero();

            if (hero == null)
            {
                return;
            }

            saveBonus += AttributeDefinitions.ComputeAbilityScoreModifier(
                hero.TryGetAttributeValue(AttributeDefinitions.Wisdom));
        }
    }

    //
    // Moon: Moonlight Step (2024): Bonus Action teleport up to 30 feet and Advantage on the next attack roll, Wisdom
    // modifier uses per long rest (restoring uses with spell slots is not supported)
    //

    internal static FeatureDefinition BuildMoonlightStep()
    {
        var conditionAdvantage = ConditionDefinitionBuilder
            .Create("ConditionCircleOfTheNightMoonlightStep")
            .SetGuiPresentation("PowerCircleOfTheNightMoonlightStep", Category.Feature,
                ConditionDefinitions.ConditionTrueStrike)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionCombatAffinityBuilder
                    .Create("CombatAffinityCircleOfTheNightMoonlightStep")
                    .SetGuiPresentationNoContent(true)
                    .SetMyAttackAdvantage(AdvantageType.Advantage)
                    .AddToDB())
            .SetSpecialInterruptions(ConditionInterruption.Attacks)
            .AddToDB();

        EffectDescription Effect()
        {
            var effect = EffectDescriptionBuilder.Create(SpellDefinitions.MistyStep).Build();

            effect.EffectForms.Add(EffectFormBuilder.ConditionForm(
                conditionAdvantage, ConditionForm.ConditionOperation.Add, true, true));

            return effect;
        }

        var power = FeatureDefinitionPowerBuilder
            .Create("PowerCircleOfTheNightMoonlightStep")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.MistyStep)
            .SetUsesAbilityBonus(ActivationTime.BonusAction, RechargeRate.LongRest, AttributeDefinitions.Wisdom)
            .SetEffectDescription(Effect())
            .AddToDB();

        // you can also regain uses by expending a level 2+ spell slot: this is a second power that spends the slot
        var powerSlot = FeatureDefinitionPowerBuilder
            .Create("PowerCircleOfTheNightMoonlightStepSlot")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.MistyStep)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(Effect())
            .AddToDB();

        var sharedMoonlight = new ModifyEffectDescriptionSharedMoonlight();

        power.AddCustomSubFeatures(sharedMoonlight);
        powerSlot.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => LowestSlotAtLeast2(c) > 0),
            new SpendSlotForMoonlightStep(),
            sharedMoonlight);

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetCircleOfTheNightMoonlightStep2024")
            .SetGuiPresentation("PowerCircleOfTheNightMoonlightStep", Category.Feature)
            .AddFeatureSet(power, powerSlot)
            .AddToDB();
    }

    private static int LowestSlotAtLeast2(RulesetCharacter character)
    {
        var repertoire = character.GetClassSpellRepertoire(CharacterClassDefinitions.Druid);

        if (repertoire == null)
        {
            return 0;
        }

        for (var level = 2; level <= 9; level++)
        {
            repertoire.GetSlotsNumber(level, out var remaining, out _);

            if (remaining > 0)
            {
                return level;
            }
        }

        return 0;
    }

    private sealed class SpendSlotForMoonlightStep : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var character = action.ActingCharacter.RulesetCharacter;
            var level = LowestSlotAtLeast2(character);

            if (level > 0)
            {
                character.GetClassSpellRepertoire(CharacterClassDefinitions.Druid)?.SpendSpellSlot(level);
            }

            yield break;
        }
    }

    //
    // Moon: Lunar Form (2024): once per turn, 2d10 extra Radiant damage with a Wild Shape form's attack
    //

    // Improved Lunar Radiance (once per turn, an extra 2d10 Radiant damage with a Wild Shape form's attack) and
    // Shared Moonlight (one willing creature teleports with you)
    internal static FeatureDefinition BuildLunarForm()
    {
        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create("AdditionalDamageCircleOfTheNightLunarForm")
            .SetGuiPresentation("FeatureCircleOfTheNightLunarForm2024", Category.Feature)
            .SetNotificationTag("LunarForm")
            .SetDamageDice(DieType.D10, 2)
            .SetSpecificDamageType(DamageTypeRadiant)
            .SetFrequencyLimit(FeatureLimitedUsage.OncePerTurn)
            .SetAttackOnly()
            .AddToDB();

        var condition = ConditionDefinitionBuilder
            .Create("ConditionCircleOfTheNightLunarForm2024")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(additionalDamage)
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureCircleOfTheNightLunarForm2024")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(BuildWildShapeAffinity("LunarForm", condition))
            .AddToDB();
    }

    private sealed class ModifyEffectDescriptionSharedMoonlight : IModifyEffectDescription
    {
        public bool IsValid(BaseDefinition definition, RulesetCharacter character, EffectDescription effectDescription)
        {
            var hero = character?.GetOriginalHero() ?? character;

            return SubclassEditionContext.Uses2024 &&
                   definition.Name is "PowerCircleOfTheNightMoonlightStep" or "PowerCircleOfTheNightMoonlightStepSlot" &&
                   hero != null &&
                   hero.GetSubclassLevel(CharacterClassDefinitions.Druid, "CircleOfTheNight") >= 14;
        }

        public EffectDescription GetEffectDescription(
            BaseDefinition definition,
            EffectDescription effectDescription,
            RulesetCharacter character,
            RulesetEffect rulesetEffect)
        {
            effectDescription.inviteOptionalAlly = true;

            return effectDescription;
        }
    }

    //
    // Moon: Circle Forms (2024): the Challenge Rating of a Wild Shape form is at most your Druid level divided by 3
    // (rounded down), so each form of the Combat Wild Shape needs three times its Challenge Rating as Druid level
    //

    private static readonly Dictionary<ShapeOptionDescription, int> OriginalShapeLevels = [];

    internal static void ApplyCircleFormsChallengeRating(bool is2024)
    {
        var power = CircleOfTheNight.PowerCircleOfTheNightWildShapeCombat;

        if (power == null)
        {
            return;
        }

        foreach (var shape in power.EffectDescription.EffectForms
                     .Where(x => x.FormType == EffectForm.EffectFormType.ShapeChange)
                     .SelectMany(x => x.ShapeChangeForm.ShapeOptions))
        {
            OriginalShapeLevels.TryAdd(shape, shape.RequiredLevel);

            shape.requiredLevel = is2024
                ? System.Math.Max(2, (int)System.Math.Ceiling(shape.SubstituteMonster.ChallengeRating * 3))
                : OriginalShapeLevels[shape];
        }
    }

    //
    // Land (2024): the land type is picked when the circle is taken and can be changed once per Long Rest. The land
    // gives its Circle spells and cantrip, and the Nature's Ward resistance (level 10)
    //

    private static readonly string[] Lands = ["Arid", "Polar", "Temperate", "Tropical"];

    private static string ConditionName(string land)
    {
        return $"ConditionCircleLandType{land}2024";
    }

    private static string MarkerName(string land)
    {
        return $"FeatureCircleLandType{land}2024";
    }

    // the land picked with the power wins over the land picked when the circle was taken
    internal static string ActiveLand(RulesetCharacter character)
    {
        var hero = character?.GetOriginalHero() ?? character;

        if (hero == null)
        {
            return null;
        }

        return Lands.FirstOrDefault(x => hero.HasConditionOfType(ConditionName(x))) ??
               Lands.FirstOrDefault(x => hero.HasAnyFeature(MarkerName(x)));
    }

    private static readonly Dictionary<string, FeatureDefinitionAutoPreparedSpells> LandSpells = [];

    private static FeatureDefinitionDamageAffinity LandResistance(string land)
    {
        return land switch
        {
            "Arid" => FeatureDefinitionDamageAffinitys.DamageAffinityFireResistance,
            "Polar" => FeatureDefinitionDamageAffinitys.DamageAffinityColdResistance,
            "Temperate" => FeatureDefinitionDamageAffinitys.DamageAffinityLightningResistance,
            _ => FeatureDefinitionDamageAffinitys.DamageAffinityPoisonResistance
        };
    }

    internal static FeatureDefinitionFeatureSet BuildLandChoice(
        System.Func<string[], SpellDefinition[]> spells,
        System.Func<int, SpellDefinition[], FeatureDefinitionAutoPreparedSpells.AutoPreparedSpellsGroup> group)
    {
        SpellDefinition[] S(params string[] names)
        {
            return spells(names);
        }

        var lands = new Dictionary<string, (SpellDefinition[] Cantrips,
            FeatureDefinitionAutoPreparedSpells.AutoPreparedSpellsGroup[] Groups)>
        {
            {
                "Arid", (S("FireBolt"), [
                    group(3, S("FireBolt", "Blur", "BurningHands")), group(5, S("Fireball")), group(7, S("Blight")),
                    group(9, S("WallOfFire"))])
            },
            {
                "Polar", (S("RayOfFrost"), [
                    group(3, S("RayOfFrost", "FogCloud", "HoldPerson")), group(5, S("SleetStorm")),
                    group(7, S("IceStorm")), group(9, S("ConeOfCold"))])
            },
            {
                "Temperate", (S("ShockingGrasp"), [
                    group(3, S("ShockingGrasp", "MistyStep", "Sleep")), group(5, S("LightningBolt")),
                    group(7, S("FreedomOfMovement")), group(9, S("MassCureWounds"))])
            },
            {
                "Tropical", (S("AcidSplash"), [
                    group(3, S("AcidSplash", "RayOfSickness", "SpellWeb")), group(5, S("StinkingCloud")),
                    group(7, S("Polymorph")), group(9, S("InsectPlague"))])
            }
        };

        var sets = new List<FeatureDefinition>();

        foreach (var land in Lands)
        {
            var (cantrips, groups) = lands[land];
            var landName = land;

            LandSpells[land] = FeatureDefinitionAutoPreparedSpellsBuilder
                .Create($"AutoPreparedSpellsCircleLand{land}2024")
                .SetGuiPresentation($"FeatureSetCircleLand{land}2024", Category.Feature)
                .SetAutoTag("Circle")
                .SetPreparedSpellGroups(groups)
                .SetSpellcastingClass(CharacterClassDefinitions.Druid)
                .AddCustomSubFeatures((RepertoireValidForAutoPreparedFeature)((repertoire, character) =>
                    repertoire.SpellCastingClass == CharacterClassDefinitions.Druid &&
                    ActiveLand(character) == landName))
                .AddToDB();

            var marker = FeatureDefinitionBuilder
                .Create(MarkerName(land))
                .SetGuiPresentation($"FeatureSetCircleLand{land}2024", Category.Feature)
                .AddToDB();

            var set = FeatureDefinitionFeatureSetBuilder
                .Create($"FeatureSetCircleLand{land}2024")
                .SetGuiPresentation(Category.Feature)
                .AddFeatureSet(marker);

            if (cantrips.Length > 0)
            {
                set.AddFeatureSet(FeatureDefinitionBonusCantripsBuilder
                    .Create($"BonusCantripsCircleLand{land}2024")
                    .SetGuiPresentationNoContent(true)
                    .SetBonusCantrips(cantrips)
                    .AddToDB());
            }

            sets.Add(set.AddToDB());
        }

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetCircleLandCircleSpells2024")
            .SetGuiPresentation(Category.Feature)
            .SetMode(FeatureDefinitionFeatureSet.FeatureSetMode.Exclusion)
            .AddFeatureSet([.. sets])
            .AddToDB();
    }

    // always granted: the spells of the active land are the only ones that are prepared
    internal static FeatureDefinition BuildLandSpells()
    {
        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetCircleLandSpells2024")
            .SetGuiPresentation("FeatureSetCircleLandCircleSpells2024", Category.Feature)
            .AddFeatureSet([.. LandSpells.Values])
            .AddToDB();
    }

    // once per Long Rest, change the land type
    internal static FeatureDefinitionPower BuildChangeLand()
    {
        var master = FeatureDefinitionPowerBuilder
            .Create("PowerCircleLandChangeLand2024")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Barkskin)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.LongRest)
            .AddToDB();

        var conditions = Lands
            .Select(x => ConditionDefinitionBuilder
                .Create(ConditionName(x))
                .SetGuiPresentation($"FeatureSetCircleLand{x}2024", Category.Feature,
                    ConditionDefinitions.ConditionBarkskin)
                .SetPossessive()
                .AddToDB())
            .ToList();

        var subPowers = new List<FeatureDefinitionPower>();

        for (var i = 0; i < Lands.Length; i++)
        {
            var forms = new List<EffectForm>();

            for (var j = 0; j < Lands.Length; j++)
            {
                if (j != i)
                {
                    forms.Add(EffectFormBuilder.ConditionForm(
                        conditions[j], ConditionForm.ConditionOperation.Remove, true, true));
                }
            }

            forms.Add(EffectFormBuilder.ConditionForm(conditions[i], ConditionForm.ConditionOperation.Add, true, true));

            var subPower = FeatureDefinitionPowerSharedPoolBuilder
                .Create($"PowerCircleLandChangeLand{Lands[i]}2024")
                .SetGuiPresentation($"FeatureSetCircleLand{Lands[i]}2024", Category.Feature,
                    SpellDefinitions.Barkskin)
                .SetSharedPool(ActivationTime.BonusAction, master)
                .SetShowCasting(false)
                .SetEffectDescription(
                    EffectDescriptionBuilder
                        .Create()
                        .SetDurationData(DurationType.UntilLongRest)
                        .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                        .SetEffectForms([.. forms])
                        .Build())
                .AddToDB();

            subPower.AddCustomSubFeatures(new RefreshAfterPower());
            subPowers.Add(subPower);
        }

        PowerBundle.RegisterPowerBundle(master, false, subPowers);

        return master;
    }

    private sealed class RefreshAfterPower : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            action.ActingCharacter.RulesetCharacter.RefreshAll();

            yield break;
        }
    }

    //
    // Nature's Ward (2024): Poison immunity and Resistance to the damage type of the active land
    //

    internal static FeatureDefinition BuildNaturesWard()
    {
        var resistance = FeatureDefinitionBuilder
            .Create("FeatureCircleLandNaturesWardResistance2024")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(new ModifyDamageAffinityNaturesWard())
            .AddToDB();

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetCircleLandNaturesWard2024")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(FeatureDefinitionConditionAffinitys.ConditionAffinityPoisonImmunity, resistance)
            .AddToDB();
    }

    private sealed class ModifyDamageAffinityNaturesWard : IModifyDamageAffinity
    {
        public void ModifyDamageAffinity(RulesetActor defender, RulesetActor attacker, List<FeatureDefinition> features)
        {
            if (defender is not RulesetCharacter character)
            {
                return;
            }

            var hero = character.GetOriginalHero() ?? character;

            if (hero.GetSubclassLevel(CharacterClassDefinitions.Druid, "CircleLand") < 10)
            {
                return;
            }

            var land = ActiveLand(hero);

            if (land != null)
            {
                features.Add(LandResistance(land));
            }
        }
    }

    //
    // Natural Recovery (2024): once per Long Rest, a level 1+ spell cast from your Circle spells does not expend its
    // spell slot (the Short Rest slot recovery of the vanilla feature stays)
    //

    internal static FeatureDefinition BuildNaturalRecoveryFreeCast()
    {
        var power = FeatureDefinitionPowerBuilder
            .Create("PowerCircleLandNaturalRecoveryFreeCast2024")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Barkskin)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .SetShowCasting(false)
            .AddToDB();

        power.AddCustomSubFeatures(ModifyPowerVisibility.Hidden);

        return FeatureDefinitionBuilder
            .Create("FeatureCircleLandNaturalRecovery2024")
            .SetGuiPresentation("PowerCircleLandNaturalRecoveryFreeCast2024", Category.Feature)
            .AddCustomSubFeatures(new NaturalRecoveryFreeCast(power))
            .AddToDB();
    }

    private sealed class NaturalRecoveryFreeCast(FeatureDefinitionPower power) : IMagicEffectFinishedByMe
    {
        public IEnumerator OnMagicEffectFinishedByMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            List<GameLocationCharacter> targets)
        {
            if (action is not CharacterActionCastSpell { Countered: false, ExecutionFailed: false } actionCastSpell ||
                actionCastSpell.ActiveSpell is not { OriginItem: null, SlotLevel: > 0, SpellRepertoire: not null } spell ||
                spell.SpellDefinition.SpellLevel == 0)
            {
                yield break;
            }

            var rulesetCaster = attacker.RulesetCharacter;
            var land = ActiveLand(rulesetCaster);

            if (land == null ||
                !LandSpells.TryGetValue(land, out var feature) ||
                !feature.AutoPreparedSpellsGroups.Any(x => x.SpellsList.Contains(spell.SpellDefinition)))
            {
                yield break;
            }

            var usablePower = PowerProvider.Get(power, rulesetCaster);

            if (rulesetCaster.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            const string StringParameter = "NaturalRecoveryFreeCast";

            yield return attacker.MyReactToSpendPower(
                usablePower,
                attacker,
                StringParameter,
                $"SpendPower{StringParameter}Description".Formatted(Category.Reaction, spell.SpellDefinition.FormatTitle()),
                ReactionValidated);

            yield break;

            void ReactionValidated()
            {
                spell.SpellRepertoire.RecoverMissingSlots(new Dictionary<int, int> { { spell.SlotLevel, 1 } });
                rulesetCaster.LogCharacterUsedPower(power);
            }
        }
    }

    //
    // Land's Aid (2024): Magic action, spend a Wild Shape use, 2d6 Necrotic to enemies in a 10 feet sphere (Constitution
    // save for half) and one ally within 60 feet regains 2d6 Hit Points. 3d6 at level 10 and 4d6 at level 14
    //

    internal static FeatureDefinitionPower BuildLandsAid()
    {
        var powerHeal = FeatureDefinitionPowerBuilder
            .Create("PowerCircleLandLandsAidHeal")
            .SetGuiPresentation("PowerCircleLandLandsAid", Category.Feature, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetHealingForm(
                                HealingComputation.Dice, 0, DieType.D6, 2, false, HealingCap.MaximumHitPoints)
                            .SetDiceAdvancement(LevelSourceType.ClassLevel, 0, 20, (1, 2), (10, 3), (14, 4))
                            .Build())
                    .SetImpactEffectParameters(SpellDefinitions.CureWounds)
                    .Build())
            .AddToDB();

        var power = FeatureDefinitionPowerBuilder
            .Create("PowerCircleLandLandsAid")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.CureWounds)
            .SetUsesFixed(ActivationTime.Action)
            .SetExplicitAbilityScore(AttributeDefinitions.Wisdom)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.Sphere, 2)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeNecrotic, 2, DieType.D6)
                            .SetDiceAdvancement(LevelSourceType.ClassLevel, 0, 20, (1, 2), (10, 3), (14, 4))
                            .Build())
                    .Build())
            .AddToDB();

        power.AddCustomSubFeatures(
            new Tabletop2024Context.CustomBehaviorSpendWildShape(1),
            new LandsAidHealing(powerHeal));

        return power;
    }

    private sealed class LandsAidHealing(FeatureDefinitionPower powerHeal) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var caster = action.ActingCharacter;
            var rulesetCaster = caster.RulesetCharacter;
            var candidates = new List<GameLocationCharacter> { caster };

            candidates.AddRange(Gui.Battle?.AllContenders
                                    .Where(x => x != caster && !x.IsOppositeSide(caster.Side) &&
                                                x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                                                caster.IsWithinRange(x, 12)) ??
                                [.. ServiceRepository.GetService<IGameLocationCharacterService>().PartyCharacters
                                    .Where(x => x != caster && caster.IsWithinRange(x, 12))]);

            var selected = 0;

            if (candidates.Count > 1)
            {
                var options = candidates.Select(x => (x.Name, true)).ToList();

                yield return caster.MyReactToSelectOption(
                    caster, "LandsAid", "CustomReactionLandsAidDescription".Localized(Category.Reaction), options,
                    option => selected = option);
            }

            caster.MyExecuteActionPowerNoCost(PowerProvider.Get(powerHeal, rulesetCaster), candidates[selected]);
        }
    }

    //
    // Nature's Sanctuary (2024): Magic action, spend a Wild Shape use, for one minute you and your allies in a 15 feet
    // cube within 120 feet have Half Cover (+2 Armor Class) and the Resistance of your Nature's Ward. As a Bonus Action
    // you can move the cube up to 60 feet. The Dexterity saving throw part of Half Cover and ending the effect when you
    // are Incapacitated are not supported
    //

    private static EffectDescription SanctuaryEffect(ConditionDefinition conditionCover, ConditionDefinition marker, int range)
    {
        return EffectDescriptionBuilder
            .Create()
            .SetDurationData(DurationType.Minute, 1)
            .SetTargetingData(Side.Ally, RangeType.Distance, range, TargetType.Cube, 3)
            .SetEffectForms(
                EffectFormBuilder.ConditionForm(conditionCover),
                EffectFormBuilder.ConditionForm(marker, ConditionForm.ConditionOperation.Add, true, true))
            .Build();
    }

    internal static FeatureDefinition BuildNaturesSanctuary()
    {
        var conditionCover = ConditionDefinitionBuilder
            .Create("ConditionCircleLandNaturesSanctuary2024")
            .SetGuiPresentation("PowerCircleLandNaturesSanctuary2024", Category.Feature,
                ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionAttributeModifierBuilder
                    .Create("AttributeModifierCircleLandNaturesSanctuary2024")
                    .SetGuiPresentationNoContent(true)
                    .SetModifier(FeatureDefinitionAttributeModifier.AttributeModifierOperation.Additive,
                        AttributeDefinitions.ArmorClass, 2)
                    .AddToDB())
            .AddToDB();

        var marker = ConditionDefinitionBuilder
            .Create("ConditionCircleLandNaturesSanctuaryActive2024")
            .SetGuiPresentation("PowerCircleLandNaturesSanctuary2024", Category.Feature,
                ConditionDefinitions.ConditionShielded)
            .SetPossessive()
            .AddToDB();

        var resistances = Lands
            .Select(x => ConditionDefinitionBuilder
                .Create($"ConditionCircleLandNaturesSanctuaryResistance{x}2024")
                .SetGuiPresentation("PowerCircleLandNaturesSanctuary2024", Category.Feature,
                    ConditionDefinitions.ConditionShielded)
                .SetPossessive()
                .SetFeatures(LandResistance(x))
                .AddToDB())
            .ToDictionary(x => x.Name.Replace("ConditionCircleLandNaturesSanctuaryResistance", string.Empty)
                .Replace("2024", string.Empty));

        var behavior = new SanctuaryBehavior(conditionCover, marker, resistances);

        var power = FeatureDefinitionPowerBuilder
            .Create("PowerCircleLandNaturesSanctuary2024")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Barkskin)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(SanctuaryEffect(conditionCover, marker, 24))
            .AddToDB();

        power.AddCustomSubFeatures(new Tabletop2024Context.CustomBehaviorSpendWildShape(1), behavior);

        var powerMove = FeatureDefinitionPowerBuilder
            .Create("PowerCircleLandNaturesSanctuaryMove2024")
            .SetGuiPresentation(Category.Feature, SpellDefinitions.Barkskin)
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(SanctuaryEffect(conditionCover, marker, 24))
            .AddToDB();

        powerMove.AddCustomSubFeatures(
            new ValidatorsValidatePowerUse(c => c.HasConditionOfType(marker.Name)),
            behavior,
            new SanctuaryMoveBehavior(conditionCover, resistances.Values));

        return FeatureDefinitionFeatureSetBuilder
            .Create("FeatureSetCircleLandNaturesSanctuary2024")
            .SetGuiPresentation("PowerCircleLandNaturesSanctuary2024", Category.Feature)
            .AddFeatureSet(power, powerMove)
            .AddToDB();
    }

    // gives the Nature's Ward Resistance to everyone in the area
    private sealed class SanctuaryBehavior(
        ConditionDefinition conditionCover,
        ConditionDefinition marker,
        Dictionary<string, ConditionDefinition> resistances) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var caster = action.ActingCharacter.RulesetCharacter;
            var land = ActiveLand(caster);

            _ = conditionCover;
            _ = marker;

            if (land == null || !resistances.TryGetValue(land, out var condition))
            {
                yield break;
            }

            foreach (var target in action.ActionParams.TargetCharacters)
            {
                var rulesetTarget = target.RulesetCharacter;

                rulesetTarget?.InflictCondition(
                    condition.Name,
                    DurationType.Minute,
                    1,
                    TurnOccurenceType.EndOfTurn,
                    AttributeDefinitions.TagEffect,
                    caster.guid,
                    caster.CurrentFaction.Name,
                    1,
                    condition.Name,
                    0,
                    0,
                    0);
            }
        }
    }

    // moving the cube removes the effect from the previous area first
    private sealed class SanctuaryMoveBehavior(
        ConditionDefinition conditionCover,
        IEnumerable<ConditionDefinition> resistances) : IPowerOrSpellInitiatedByMe
    {
        public IEnumerator OnPowerOrSpellInitiatedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var caster = action.ActingCharacter.RulesetCharacter;
            var names = resistances.Select(x => x.Name).Append(conditionCover.Name).ToList();
            var service = ServiceRepository.GetService<IGameLocationCharacterService>();
            var characters = (Gui.Battle?.AllContenders ??
                              service.PartyCharacters.Union(service.GuestCharacters)).ToList();

            foreach (var rulesetCharacter in characters.Select(x => x.RulesetCharacter).Where(x => x != null))
            {
                foreach (var name in names)
                {
                    while (rulesetCharacter.TryGetConditionOfCategoryAndType(
                               AttributeDefinitions.TagEffect, name, out var condition) &&
                           condition.SourceGuid == caster.guid)
                    {
                        rulesetCharacter.RemoveCondition(condition);
                    }
                }
            }

            yield break;
        }
    }
}
