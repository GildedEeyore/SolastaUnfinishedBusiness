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
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Properties;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Spells;

// Spells from Arcana Unleashed and the Player's Handbook that the base game lacks
internal static partial class SpellBuilders
{
    // clones a vanilla condition into one of our own, so that its text and duration can be changed freely
    private static ConditionDefinition BuildConditionClone(
        ConditionDefinition parent, string name, ConditionType type = ConditionType.Detrimental)
    {
        return ConditionDefinitionBuilder
            .Create(parent, name)
            .SetOrUpdateGuiPresentation(Category.Condition)
            .SetParentCondition(parent)
            .SetConditionType(type)
            .SetFeatures()
            .AddToDB();
    }

    #region Fount of Moonlight

    internal static SpellDefinition BuildFountOfMoonlight()
    {
        const string NAME = "FountOfMoonlight";

        var sprite = Sprites.GetSprite(NAME, Resources.FountOfMoonlight, 128);

        // borrow the Light spell's color and visual
        var lightSourceForm = Light.EffectDescription
            .GetFirstFormOfType(EffectForm.EffectFormType.LightSource).LightSourceForm;

        var conditionBlinded = BuildConditionClone(ConditionDefinitions.ConditionBlinded, $"Condition{NAME}Blinded");

        // the reaction: Constitution save or Blinded until the end of the creature's next turn
        var powerBlind = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Blind")
            .SetGuiPresentation(NAME, Category.Spell, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round, 1, TurnOccurenceType.EndOfTurn)
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 12, TargetType.IndividualsUnique)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionBlinded, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetImpactEffectParameters(GuidingBolt)
                    .Build())
            .AddToDB();

        var additionalDamage = FeatureDefinitionAdditionalDamageBuilder
            .Create($"AdditionalDamage{NAME}")
            .SetGuiPresentation(NAME, Category.Spell)
            .SetNotificationTag(NAME)
            .SetAttackModeOnly()
            .SetRequiredProperty(RestrictedContextRequiredProperty.MeleeWeapon)
            .SetDamageDice(DieType.D6, 2)
            .SetSpecificDamageType(DamageTypeRadiant)
            .AddToDB();

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(FeatureDefinitionDamageAffinitys.DamageAffinityRadiantResistance, additionalDamage)
            .AddToDB();

        condition.AddCustomSubFeatures(new CustomBehaviorFountOfMoonlight(powerBlind),
            new CustomBehaviorPersonalLight("FountOfMoonlight", 4, 8, lightSourceForm));

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(4)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(
                        // the Bright Light (20-foot radius) and Dim Light (20 feet more) is a personal light source
                        // that follows the caster, added and removed with the condition
                        EffectFormBuilder.ConditionForm(condition))
                    .SetParticleEffectParameters(Daylight)
                    .Build())
            .AddToDB();
    }

    // a light that follows the character while the condition lasts (a light source form does not work on self)
    internal sealed class CustomBehaviorPersonalLight(
        string name,
        int brightRange,
        int dimRange,
        LightSourceForm lightSourceForm) : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            var locationCharacter = GameLocationCharacter.GetFromActor(target);

            if (locationCharacter == null)
            {
                return;
            }

            target.PersonalLightSource?.Unregister();
            target.PersonalLightSource = new RulesetLightSource(
                lightSourceForm.Color,
                brightRange,
                dimRange,
                lightSourceForm.GraphicsPrefabAssetGUID,
                LightSourceType.Basic,
                name,
                target.Guid);

            target.PersonalLightSource.Register(true);

            ServiceRepository.GetService<IGameLocationVisibilityService>()?
                .AddCharacterLightSource(locationCharacter, target.PersonalLightSource);
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            if (target.PersonalLightSource is not { } light || light.Name != name)
            {
                return;
            }

            var locationCharacter = GameLocationCharacter.GetFromActor(target);

            if (locationCharacter != null)
            {
                ServiceRepository.GetService<IGameLocationVisibilityService>()?
                    .RemoveCharacterLightSource(locationCharacter, target.PersonalLightSource);
            }

            target.PersonalLightSource.Unregister();
            target.PersonalLightSource = null;
        }
    }

    // immediately after you take damage from a creature you can see within 60 feet, a reaction blinds it on a failed save
    private sealed class CustomBehaviorFountOfMoonlight(FeatureDefinitionPower powerBlind)
        : IPhysicalAttackFinishedOnMe, IMagicEffectFinishedOnMe
    {
        public IEnumerator OnMagicEffectFinishedOnMe(
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            List<GameLocationCharacter> targets)
        {
            var effectForms = action.ActionParams.RulesetEffect?.EffectDescription.EffectForms;

            if (effectForms == null || effectForms.All(x => x.FormType != EffectForm.EffectFormType.Damage))
            {
                yield break;
            }

            yield return HandleReaction(null, attacker, defender);
        }

        public IEnumerator OnPhysicalAttackFinishedOnMe(
            GameLocationBattleManager battleManager,
            CharacterAction action,
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RollOutcome rollOutcome,
            int damageAmount)
        {
            if (damageAmount <= 0)
            {
                yield break;
            }

            yield return HandleReaction(battleManager, attacker, defender);
        }

        private IEnumerator HandleReaction(
            GameLocationBattleManager battleManager,
            GameLocationCharacter attacker,
            GameLocationCharacter defender)
        {
            var rulesetDefender = defender.RulesetCharacter;

            attacker = attacker.GetEffectControllerOrSelf();

            if (rulesetDefender is not { IsDeadOrDyingOrUnconscious: false } ||
                attacker == defender ||
                attacker.Side == defender.Side ||
                attacker.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } ||
                !defender.CanReact() ||
                !defender.CanPerceiveTarget(attacker) ||
                !defender.IsWithinRange(attacker, 12))
            {
                yield break;
            }

            yield return defender.MyReactToDoNothing(
                ExtraActionId.DoNothingReaction,
                attacker,
                "FountOfMoonlight",
                "CustomReactionFountOfMoonlightDescription".Formatted(Category.Reaction, attacker.Name),
                ReactionValidated,
                battleManager: battleManager);

            yield break;

            void ReactionValidated()
            {
                defender.MyExecuteActionSpendPower(PowerProvider.Get(powerBlind, rulesetDefender), attacker);
            }
        }
    }

    #endregion

    #region Entrancing Mirrors

    internal static SpellDefinition BuildEntrancingMirrors()
    {
        const string NAME = "EntrancingMirrors";

        var conditionStunned = BuildConditionClone(ConditionDefinitions.ConditionStunned, $"Condition{NAME}Stunned");

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.EntrancingMirrors, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolIllusion)
            .SetSpellLevel(8)
            .SetCastingTime(ActivationTime.Action)
            // RAW a mirror shard: a component pouch is enough
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    // 90 feet, up to three creatures
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 18, TargetType.IndividualsUnique, 3)
                    .SetSavingThrowData(false, AttributeDefinitions.Intelligence, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypePsychic, 7, DieType.D6)
                            .Build(),
                        // a Stunned target repeats the save at the end of each of its turns
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates, TurnOccurenceType.EndOfTurn, true)
                            .SetConditionForm(conditionStunned, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(HypnoticPattern)
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Lightning Ring

    internal static SpellDefinition BuildLightningRing()
    {
        const string NAME = "LightningRing";

        var sprite = Sprites.GetSprite(NAME, Resources.LightningRing, 128);

        var conditionDeafened = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionDeafened, $"Condition{NAME}Deafened")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .SetParentCondition(ConditionDefinitions.ConditionDeafened)
            .SetConditionType(ConditionType.Detrimental)
            .SetSpecialDuration(DurationType.Minute, 1)
            .SetFeatures()
            .AddToDB();

        // Magic action while the spell is active: a 60-foot line
        var powerLine = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Line")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    // RAW the line is 5 feet wide, like all Solasta lines
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Line, 12)
                    .ExcludeCaster()
                    .SetSavingThrowData(false, AttributeDefinitions.Dexterity, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeLightning, 6, DieType.D6)
                            .Build())
                    .SetParticleEffectParameters(LightningBolt)
                    .Build())
            .AddToDB();

        var conditionLine = ConditionDefinitionBuilder
            .Create($"Condition{NAME}Line")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetSilent(Silent.WhenAddedOrRemoved)
            // crackling lightning around the caster (the Shocked effect), not the Spirit Guardians spirits
            .CopyParticleReferences(ConditionDefinitions.ConditionShocked)
            .SetFeatures(powerLine)
            .AddCustomSubFeatures(AddUsablePowersFromCondition.Marker)
            .AddToDB();

        // the recurring emanation effects ignore ExcludeCaster, so keep the caster out of them
        conditionLine.AddCustomSubFeatures(new FilterRulesetEffectTargetsLightningRing(conditionLine));

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolEvocation)
            .SetSpellLevel(8)
            .SetCastingTime(ActivationTime.BonusAction)
            // RAW a bit of fur and a glass ring: a component pouch is enough
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    // 10-foot Emanation
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Sphere, 2)
                    .ExcludeCaster()
                    .SetRecurrentEffect(
                        RecurrentEffect.OnActivation | RecurrentEffect.OnEnter | RecurrentEffect.OnMove |
                        RecurrentEffect.OnTurnEnd)
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeLightning, 3, DieType.D6)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .SetDamageForm(DamageTypeThunder, 3, DieType.D6)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionDeafened, ConditionForm.ConditionOperation.Add)
                            .Build(),
                        EffectFormBuilder.ConditionForm(
                            conditionLine, ConditionForm.ConditionOperation.Add, true, true))
                    .SetParticleEffectParameters(LightningBolt)
                    .Build())
            .AddToDB();
    }

    private sealed class FilterRulesetEffectTargetsLightningRing(ConditionDefinition conditionLine)
        : IFilterRulesetEffectTargets
    {
        public bool CanAffectTarget(RulesetEffect rulesetEffect, GameLocationCharacter caster,
            GameLocationCharacter target)
        {
            return rulesetEffect.SourceDefinition is not SpellDefinition { Name: "LightningRing" } ||
                   caster != target ||
                   !caster.RulesetCharacter.HasConditionOfCategoryAndType(
                       AttributeDefinitions.TagEffect, conditionLine.Name);
        }
    }

    #endregion

    #region Waves of Exhaustion

    internal static SpellDefinition BuildWavesOfExhaustion()
    {
        const string NAME = "WavesOfExhaustion";

        var sprite = Sprites.GetSprite(NAME, Resources.WavesOfExhaustion, 128);

        // Solasta has a single Exhausted condition, so the 2024 Exhaustion levels are stacked instances of this one:
        // every instance gives -2 to D20 Tests and -5 feet of Speed, up to 4 levels
        var movementAffinityExhausted = FeatureDefinitionMovementAffinityBuilder
            .Create($"MovementAffinity{NAME}Exhausted")
            .SetGuiPresentation($"Condition{NAME}Exhausted", Category.Condition, Gui.NoLocalization)
            .SetBaseSpeedAdditiveModifier(-1)
            .AddToDB();

        var conditionExhausted = ConditionDefinitionBuilder
            .Create(ConditionDefinitions.ConditionExhausted, $"Condition{NAME}Exhausted")
            .SetOrUpdateGuiPresentation(Category.Condition)
            .SetParentCondition(ConditionDefinitions.ConditionExhausted)
            .SetConditionType(ConditionType.Detrimental)
            .SetFeatures(movementAffinityExhausted)
            .AllowMultipleInstances()
            .AddToDB();

        conditionExhausted.AddCustomSubFeatures(new CustomBehaviorWavesExhaustion(conditionExhausted));

        var powerWave = FeatureDefinitionPowerBuilder
            .Create($"Power{NAME}Wave")
            .SetGuiPresentation(Category.Feature, sprite)
            .SetUsesFixed(ActivationTime.Action)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    // 60-foot Cone
                    .SetTargetingData(Side.All, RangeType.Self, 0, TargetType.Cone, 12)
                    .ExcludeCaster()
                    .SetSavingThrowData(false, AttributeDefinitions.Constitution, false,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .SetConditionForm(conditionExhausted, ConditionForm.ConditionOperation.Add)
                            .Build())
                    .SetParticleEffectParameters(Fear)
                    .Build())
            .AddToDB();

        var conditionWave = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBlessed)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetFeatures(powerWave)
            .AddCustomSubFeatures(
                AddUsablePowersFromCondition.Marker,
                new OnConditionAddedOrRemovedWavesOfExhaustion(conditionExhausted))
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, sprite)
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolNecromancy)
            .SetSpellLevel(5)
            .SetCastingTime(ActivationTime.BonusAction)
            // RAW a piece of dried meat: a component pouch is enough
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Attack)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(conditionWave))
                    .SetParticleEffectParameters(Fear)
                    .Build())
            .AddToDB();
    }

    // each instance of the condition is one Exhaustion level: -2 to attack rolls, ability checks and saving throws
    // shared with Dirge, which allows more levels
    private sealed class CustomBehaviorWavesExhaustion(ConditionDefinition conditionExhausted, int maxLevel = 4)
        : IModifyAttackActionModifier, IRollSavingThrowInitiated, IModifyAbilityCheck, IOnConditionAddedOrRemoved
    {

        public void MinRoll(
            RulesetCharacter character,
            int baseBonus,
            string abilityScoreName,
            string proficiencyName,
            List<TrendInfo> advantageTrends,
            List<TrendInfo> modifierTrends,
            ref int rollModifier,
            ref int minRoll)
        {
            rollModifier -= 2;
            modifierTrends.Add(new TrendInfo(-2, FeatureSourceType.Condition, conditionExhausted.Name, null));
        }

        public void OnAttackComputeModifier(
            RulesetCharacter myself,
            RulesetCharacter defender,
            BattleDefinitions.AttackProximity attackProximity,
            RulesetAttackMode attackMode,
            string effectName,
            ref ActionModifier attackModifier)
        {
            attackModifier.AttackRollModifier -= 2;
        }

        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // the spell can't increase the Exhaustion level above its maximum
            if (target.AllConditions.Count(x => x.ConditionDefinition == conditionExhausted) > maxLevel)
            {
                target.RemoveCondition(rulesetCondition);
            }
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // empty
        }

        public void OnSavingThrowInitiated(
            RulesetActor rulesetActorCaster,
            RulesetActor rulesetActorDefender,
            ref int saveBonus,
            ref string abilityScoreName,
            BaseDefinition sourceDefinition,
            List<TrendInfo> modifierTrends,
            List<TrendInfo> advantageTrends,
            ref int rollModifier,
            ref int saveDC,
            ref bool hasHitVisual,
            RollOutcome outcome,
            int outcomeDelta,
            List<EffectForm> effectForms)
        {
            rollModifier -= 2;
            modifierTrends.Add(new TrendInfo(-2, FeatureSourceType.Condition, conditionExhausted.Name, null));
        }
    }

    // the exhaustion gained from the spell is removed when the spell ends
    private sealed class OnConditionAddedOrRemovedWavesOfExhaustion(ConditionDefinition conditionExhausted)
        : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // empty
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            var locationCharacterService = ServiceRepository.GetService<IGameLocationCharacterService>();
            var contenders = Gui.Battle?.AllContenders ??
                             locationCharacterService.PartyCharacters.Union(locationCharacterService.GuestCharacters);

            foreach (var contender in contenders.ToArray())
            {
                var rulesetContender = contender.RulesetCharacter;

                if (rulesetContender == null)
                {
                    continue;
                }

                foreach (var activeCondition in rulesetContender.AllConditions
                             .Where(x => x.ConditionDefinition == conditionExhausted && x.SourceGuid == target.Guid)
                             .ToArray())
                {
                    rulesetContender.RemoveCondition(activeCondition);
                }
            }
        }
    }

    #endregion

    #region Iron Body

    internal static SpellDefinition BuildIronBody()
    {
        // not exposed by the release database helper
        FeatureDefinitionDamageAffinity DA(string name) => GetDefinition<FeatureDefinitionDamageAffinity>(name);
        FeatureDefinitionConditionAffinity CA(string name) => GetDefinition<FeatureDefinitionConditionAffinity>(name);

        const string NAME = "IronBody";

        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionStoneskin)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetFeatures(
                FeatureDefinitionConditionAffinitys.ConditionAffinityExhaustionImmunity,
                DA("DamageAffinityBludgeoningResistance"),
                FeatureDefinitionDamageAffinitys.DamageAffinityFireResistance,
                DA("DamageAffinityPiercingResistance"),
                DA("DamageAffinitySlashingResistance"),
                FeatureDefinitionDamageAffinitys.DamageAffinityPoisonImmunity,
                CA("ConditionAffinityParalyzedmmunity"),
                CA("ConditionAffinityPetrifiedImmunity"),
                FeatureDefinitionConditionAffinitys.ConditionAffinityPoisonImmunity)
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.IronBody, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolTransmutation)
            .SetSpellLevel(8)
            .SetCastingTime(ActivationTime.Action)
            // RAW diamond dust worth 250+ GP that the spell consumes: a component pouch is enough
            .SetMaterialComponent(MaterialComponentType.Mundane)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Buff)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Hour, 1)
                    .SetTargetingData(Side.Ally, RangeType.Touch, 0, TargetType.IndividualsUnique)
                    .SetEffectForms(
                        // Paralyzed, Petrified and Poisoned end immediately for the target
                        EffectFormBuilder.ConditionForm(
                            ConditionDefinitions.ConditionParalyzed, ConditionForm.ConditionOperation.Remove),
                        EffectFormBuilder.ConditionForm(
                            ConditionDefinitions.ConditionPetrified, ConditionForm.ConditionOperation.Remove),
                        EffectFormBuilder.ConditionForm(
                            ConditionDefinitions.ConditionPoisoned, ConditionForm.ConditionOperation.Remove),
                        EffectFormBuilder.ConditionForm(condition))
                    .SetParticleEffectParameters(Stoneskin)
                    .Build())
            .AddToDB();
    }

    #endregion

    #region Aura of Evasion

    internal static SpellDefinition BuildAuraOfEvasion()
    {
        const string NAME = "AuraOfEvasion";

        var savingThrowAffinity = FeatureDefinitionSavingThrowAffinityBuilder
            .Create($"SavingThrowAffinity{NAME}")
            .SetGuiPresentation($"Condition{NAME}", Category.Condition, Gui.NoLocalization)
            .SetAffinities(CharacterSavingThrowAffinity.Advantage, false, AttributeDefinitions.Dexterity)
            .AddToDB();

        // a creature with the Incapacitated condition gets no benefit
        var condition = ConditionDefinitionBuilder
            .Create($"Condition{NAME}")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionHeroism)
            .SetPossessive()
            .SetConditionType(ConditionType.Beneficial)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetCancellingConditions(ConditionDefinitions.ConditionIncapacitated)
            .SetFeatures(savingThrowAffinity, FeatureDefinitionSavingThrowAffinitys.SavingThrowAffinityRogueEvasion)
            .AddToDB();

        return SpellDefinitionBuilder
            .Create(NAME)
            .SetGuiPresentation(Category.Spell, Sprites.GetSprite(NAME, Resources.AuraOfEvasion, 128))
            .SetSchoolOfMagic(SchoolOfMagicDefinitions.SchoolAbjuration)
            .SetSpellLevel(7)
            .SetCastingTime(ActivationTime.Action)
            .SetMaterialComponent(MaterialComponentType.None)
            .SetVerboseComponent(true)
            .SetSomaticComponent(true)
            .SetRequiresConcentration(true)
            .SetVocalSpellSameType(VocalSpellSemeType.Defense)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    // 30-foot Emanation
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Sphere, 6)
                    .SetRecurrentEffect(
                        RecurrentEffect.OnActivation | RecurrentEffect.OnEnter | RecurrentEffect.OnTurnStart)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(condition))
                    .SetParticleEffectParameters(ProtectionFromEnergyLightning)
                    .Build())
            .AddToDB();
    }

    #endregion
}
