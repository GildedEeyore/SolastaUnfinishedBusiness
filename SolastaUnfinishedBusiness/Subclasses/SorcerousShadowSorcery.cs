using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Validators;
using SolastaUnfinishedBusiness.Properties;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.CharacterClassDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionPowers;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;

namespace SolastaUnfinishedBusiness.Subclasses;

// 2024 Shadow Sorcery (Ravenloft: The Horrors Within). Umbral Form: the Incorporeal Movement lets you walk through
// enemy creatures (the 1d10 Force damage for ending a turn inside one never applies as the game doesn't allow it)
[UsedImplicitly]
public sealed class SorcerousShadowSorcery : AbstractSubclass
{
    private const string Name = "SorcerousShadowSorcery";
    private const string OriginTag = "Origin";
    private const string SummonBeastName = "SummonBeast";
    private const int BeastsSlotLevel = 2;
    private const int BeastsMaxSlotLevel = 6;
    private static readonly string[] BeastForms = ["Air", "Land", "Water"];

    private static FeatureDefinitionAutoPreparedSpells _autoPreparedSpells;
    private static ConditionDefinition _conditionBeastsOfIllOmen;
    private static ConditionDefinition _conditionUmbralForm;

    private const string InnateSorceryConditionName = "ConditionSorcererInnateSorcery";

    // last damage instance each character took, used to work out the Strength of the Grave save DC
    private static readonly Dictionary<ulong, int> LastDamage = [];

    public SorcerousShadowSorcery()
    {
        // LEVEL 03 (moved by the 2024 sorcerer origin option like the other origins)

        // Shadow Spells

        // Hunger of Hadar (the mod's Hunger of the Void) is added in LateLoad. Nondetection does not exist in the game and
        // is replaced with Vampiric Touch, and Creation is replaced with Cloudkill
        _autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation(Category.Feature)
            .SetAutoTag(OriginTag)
            .SetSpellcastingClass(Sorcerer)
            .AddPreparedSpellGroup(3, Bane, Darkness, InflictWounds, PassWithoutTrace)
            .AddPreparedSpellGroup(5, VampiricTouch)
            .AddPreparedSpellGroup(7, GreaterInvisibility, PhantasmalKiller)
            .AddPreparedSpellGroup(9, Contagion, CloudKill)
            .AddToDB();

        // Power of Shadow

        // Eyes of the Dark: Darkvision 120 ft and Blindsight 10 ft
        // marker: you see through the Darkness you cast yourself
        var featureOwnDarkness = FeatureDefinitionBuilder
            .Create($"Feature{Name}OwnDarkness")
            .SetGuiPresentationNoContent(true)
            .AddToDB();

        var featureSetEyesOfTheDark = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}EyesOfTheDark")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                FeatureDefinitionSenses.SenseDarkvision24,
                GetDefinition<FeatureDefinitionSense>("SenseBlindSight2"),
                featureOwnDarkness)
            .AddToDB();

        // Strength of the Grave
        var powerStrengthOfTheGrave = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}StrengthOfTheGrave")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerStrengthOfTheGrave", Resources.PowerStrengthOfTheGrave, 128))
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest)
            .SetShowCasting(false)
            .AddToDB();

        var behaviorStrengthOfTheGrave = new CustomBehaviorStrengthOfTheGrave(powerStrengthOfTheGrave);

        powerStrengthOfTheGrave.AddCustomSubFeatures(ModifyPowerVisibility.Hidden, behaviorStrengthOfTheGrave);

        var featureSetStrengthOfTheGrave = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}StrengthOfTheGrave")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerStrengthOfTheGrave)
            .AddToDB();

        var featureSetPowerOfShadow = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}PowerOfShadow")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(featureSetEyesOfTheDark, featureSetStrengthOfTheGrave)
            .AddToDB();

        // LEVEL 06

        // Beasts of Ill Omen

        _conditionBeastsOfIllOmen = ConditionDefinitionBuilder
            .Create($"Condition{Name}BeastsOfIllOmen")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBaned)
            .SetPossessive()
            .SetSilent(Silent.WhenAddedOrRemoved)
            .AddToDB();

        var beastPowers = new List<FeatureDefinitionPower>();
        var powerBeasts = BuildBeastsMaster(string.Empty);
        var powerBeastsSlot = BuildBeastsMaster("Slot");
        var subPowers = new List<FeatureDefinitionPower>();
        var subPowersSlot = new List<FeatureDefinitionPower>();

        foreach (var form in BeastForms)
        {
            subPowers.Add(BuildPowerBeasts(form, 0));

            for (var slotLevel = BeastsSlotLevel; slotLevel <= BeastsMaxSlotLevel; slotLevel++)
            {
                subPowersSlot.Add(BuildPowerBeasts(form, slotLevel));
            }
        }

        PowerBundle.RegisterPowerBundle(powerBeasts, true, subPowers);
        PowerBundle.RegisterPowerBundle(powerBeastsSlot, true, subPowersSlot);
        beastPowers.AddRange([powerBeasts, .. subPowers, powerBeastsSlot, .. subPowersSlot]);

        var featureSetBeastsOfIllOmen = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}BeastsOfIllOmen")
            .SetGuiPresentation(Category.Feature)
            .SetFeatureSet([.. beastPowers])
            .AddToDB();

        // LEVEL 14

        // Shadow Walk

        var powerShadowWalk = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}ShadowWalk")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerShadowWalk", Resources.PowerShadowWalk, 128))
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, 24, TargetType.Position)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.TeleportToDestination)
                            .Build())
                    .SetParticleEffectParameters(PowerRoguishDarkweaverShadowy)
                    .Build())
            .AddCustomSubFeatures(new FilterTargetingPositionShadowWalk())
            .AddToDB();

        var featureSetShadowWalk = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}ShadowWalk")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerShadowWalk)
            .AddToDB();

        // LEVEL 18

        // Umbral Form

        _conditionUmbralForm = ConditionDefinitionBuilder
            .Create($"Condition{Name}UmbralForm")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionDarkvision)
            .SetPossessive()
            .SetFeatures(
                FeatureDefinitionDamageAffinitys.DamageAffinityAcidResistance,
                FeatureDefinitionDamageAffinitys.DamageAffinityBludgeoningResistanceTrue,
                FeatureDefinitionDamageAffinitys.DamageAffinityColdResistance,
                FeatureDefinitionDamageAffinitys.DamageAffinityFireResistance,
                FeatureDefinitionDamageAffinitys.DamageAffinityLightningResistance,
                FeatureDefinitionDamageAffinitys.DamageAffinityNecroticResistance,
                FeatureDefinitionDamageAffinitys.DamageAffinityPiercingResistanceTrue,
                FeatureDefinitionDamageAffinitys.DamageAffinityPoisonResistance,
                FeatureDefinitionDamageAffinitys.DamageAffinityPsychicResistance,
                FeatureDefinitionDamageAffinitys.DamageAffinitySlashingResistanceTrue,
                FeatureDefinitionDamageAffinitys.DamageAffinityThunderResistance)
            .AddToDB();

        IncorporealMovement.Register(_conditionUmbralForm.Name);

        var powerUmbralForm = BuildPowerUmbralForm(string.Empty);
        var powerUmbralFormRestored = BuildPowerUmbralForm("Restored");

        // once per Long Rest, or again by spending 6 Sorcery Points
        powerUmbralForm.AddCustomSubFeatures(new ValidatorsValidatePowerUse(c =>
            ValidatorsCharacter.HasAnyOfConditions(InnateSorceryConditionName)(c) &&
            !c.HasConditionOfType(_conditionUmbralForm.Name)));
        powerUmbralFormRestored.AddCustomSubFeatures(new ValidatorsValidatePowerUse(c =>
            ValidatorsCharacter.HasAnyOfConditions(InnateSorceryConditionName)(c) &&
            !c.HasConditionOfType(_conditionUmbralForm.Name) &&
            c.GetRemainingPowerUses(powerUmbralForm) == 0));

        var featureSetUmbralForm = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}UmbralForm")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerUmbralForm, powerUmbralFormRestored)
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.SorcerousShadowSorcery, 256))
            .AddFeaturesAtLevel(1, _autoPreparedSpells, featureSetPowerOfShadow)
            .AddFeaturesAtLevel(6, featureSetBeastsOfIllOmen)
            .AddFeaturesAtLevel(14, featureSetShadowWalk)
            .AddFeaturesAtLevel(18, featureSetUmbralForm)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => Sorcerer;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceSorcerousOrigin;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    // spells of this mod are not in the database yet when the subclass is built
    internal static void LateLoad()
    {
        PsionClass.AddLateAutoPreparedSpells(_autoPreparedSpells, (5, "HungerOfTheVoid"));

        // the 2024 Innate Sorcery condition belongs to the sorcerer 2024 context
        if (DatabaseRepository.GetDatabase<ConditionDefinition>()
            .TryGetElement(InnateSorceryConditionName, out var innateSorcery))
        {
            innateSorcery.AddCustomSubFeatures(new OnConditionAddedOrRemovedInnateSorceryEnded());
        }
    }

    //
    // Umbral Form
    //

    // no action, 1 minute (as long as Innate Sorcery lasts, see LateLoad)
    private static FeatureDefinitionPower BuildPowerUmbralForm(string suffix)
    {
        var restored = suffix.Length > 0;
        var builder = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}UmbralForm{suffix}")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerShadowWalk", Resources.PowerShadowWalk, 128))
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 1)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(EffectFormBuilder.ConditionForm(_conditionUmbralForm))
                    .SetParticleEffectParameters(PowerRoguishDarkweaverShadowy)
                    .Build());

        builder = restored
            ? builder.SetUsesFixed(ActivationTime.NoCost, RechargeRate.SorceryPoints, 6, 0)
            : builder.SetUsesFixed(ActivationTime.NoCost, RechargeRate.LongRest);

        return builder.AddToDB();
    }

    // Umbral Form ends when Innate Sorcery does
    private sealed class OnConditionAddedOrRemovedInnateSorceryEnded : IOnConditionAddedOrRemoved
    {
        public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            // nothing to do
        }

        public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
        {
            target.RemoveAllConditionsOfType(_conditionUmbralForm.Name);
        }
    }

    //
    // Beasts of Ill Omen
    //

    // Summon Beast without a slot, preparation or material component, as a Bonus Action for 3 Sorcery Points. The beast is
    // summoned at the spell's base level, lasts 1 minute and needs no Concentration
    private static FeatureDefinitionPower BuildBeastsMaster(string suffix)
    {
        return FeatureDefinitionPowerBuilder
            .Create($"Power{Name}BeastsOfIllOmen{suffix}")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerBeastsOfIllOmen", Resources.PowerBeastsOfIllOmen, 128))
            .SetUsesFixed(ActivationTime.BonusAction)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .Build())
            .AddToDB();
    }

    private static FeatureDefinitionPower BuildPowerBeasts(string form, int slotLevel)
    {
        var slot = slotLevel > 0;
        var suffix = slot ? $"Slot{slotLevel}" : string.Empty;
        var builder = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}BeastsOfIllOmen{form}{suffix}")
            .SetGuiPresentation(Category.Feature,
                Sprites.GetSprite("PowerBeastsOfIllOmen", Resources.PowerBeastsOfIllOmen, 128))
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Ally, RangeType.Distance, 18, TargetType.Position)
                    .Build());

        builder = slot
            ? builder.SetUsesFixed(ActivationTime.BonusAction)
            : builder.SetUsesFixed(ActivationTime.BonusAction, RechargeRate.SorceryPoints, 3, 0);

        var power = builder.AddToDB();

        power.AddCustomSubFeatures(
            ModifyPowerVisibility.Hidden,
            new ValidatorsValidatePowerUse(c => !slot || HasSlot(c, slotLevel)),
            new PowerOrSpellFinishedByMeBeasts(form, slotLevel));

        return power;
    }

    private static bool HasSlot(RulesetCharacter character, int level)
    {
        var repertoire = character.GetClassSpellRepertoire(Sorcerer);

        if (repertoire == null || level > repertoire.MaxSpellLevelOfSpellCastingLevel)
        {
            return false;
        }

        repertoire.GetSlotsNumber(level, out var remaining, out _);

        return remaining > 0;
    }

    // casting it again dismisses the beasts of a previous casting, so they can't be stacked
    private static void DismissPreviousBeasts(GameLocationCharacter caster)
    {
        if (Gui.Battle == null)
        {
            return;
        }

        foreach (var x in Gui.Battle.AllContenders.Where(x => x.Side == caster.Side).ToArray())
        {
            if (x.RulesetCharacter is not RulesetCharacterMonster monster ||
                !monster.MonsterDefinition.Name.StartsWith(SummonBeastName))
            {
                continue;
            }

            foreach (var condition in monster.AllConditionsForEnumeration.ToArray())
            {
                if (condition.ConditionDefinition.Name == ConditionConjuredCreature &&
                    condition.SourceGuid == caster.RulesetCharacter.Guid)
                {
                    monster.RemoveCondition(condition);
                }
            }
        }
    }

    private sealed class PowerOrSpellFinishedByMeBeasts(string form, int slotLevel) : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var attacker = action.ActingCharacter;
            var rulesetCaster = attacker.RulesetCharacter;
            var level = slotLevel > 0 ? slotLevel : BeastsSlotLevel;

            if (slotLevel > 0)
            {
                var repertoire = rulesetCaster.GetClassSpellRepertoire(Sorcerer);

                repertoire.usedSpellsSlots.TryGetValue(level, out var used);
                repertoire.usedSpellsSlots[level] = used + 1;
                repertoire.RepertoireRefreshed?.Invoke(repertoire);
            }

            var spell = BuildSpell(form, level);

            if (spell == null)
            {
                yield break;
            }

            DismissPreviousBeasts(attacker);

            // Disadvantage on saves against your spells for creatures next to the beast, see OnSavingThrowBeastsOfIllOmen
            rulesetCaster.InflictCondition(
                _conditionBeastsOfIllOmen.Name,
                DurationType.Minute,
                1,
                TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCaster.Guid,
                rulesetCaster.CurrentFaction.Name,
                1,
                _conditionBeastsOfIllOmen.Name,
                0,
                0,
                0);

            attacker.MyExecuteActionCastNoCost(spell, level, action.ActionParams);
        }
    }

    // the Summon Beast spells of this mod are one per form and slot level: a copy without Concentration that lasts 1 minute
    private static SpellDefinition BuildSpell(string form, int level)
    {
        var db = DatabaseRepository.GetDatabase<SpellDefinition>();

        if (!db.TryGetElement($"{SummonBeastName}{form}{level}", out var original))
        {
            return null;
        }

        var name = $"{Name}BeastsOfIllOmen{form}{level}Spell";

        if (db.TryGetElement(name, out var existing))
        {
            return existing;
        }

        var spell = SpellDefinitionBuilder
            .Create(original, name)
            .SetRequiresConcentration(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create(original.EffectDescription)
                    .SetDurationData(DurationType.Minute, 1)
                    .Build())
            .AddToDB();

        foreach (var subFeature in original.GetAllSubFeaturesOfType<IPowerOrSpellFinishedByMe>())
        {
            spell.AddCustomSubFeatures(subFeature);
        }

        return spell;
    }

    // enemies within 5 feet of one of your Summon Beast creatures have Disadvantage on saves against your spells
    internal static void OnSavingThrowBeastsOfIllOmen(
        RulesetActor rulesetActorCaster,
        RulesetActor rulesetActorTarget,
        BaseDefinition sourceDefinition,
        List<TrendInfo> advantageTrends)
    {
        if (_conditionBeastsOfIllOmen == null ||
            sourceDefinition is not SpellDefinition ||
            rulesetActorCaster is not RulesetCharacter rulesetCaster ||
            !rulesetCaster.HasConditionOfType(_conditionBeastsOfIllOmen.Name) ||
            rulesetActorTarget is not RulesetCharacter rulesetTarget ||
            Gui.Battle == null)
        {
            return;
        }

        var target = GameLocationCharacter.GetFromActor(rulesetTarget);
        var caster = GameLocationCharacter.GetFromActor(rulesetCaster);

        if (target == null || caster == null ||
            !caster.IsOppositeSide(target.Side))
        {
            return;
        }

        var beastNear = Gui.Battle.AllContenders.Any(x =>
            x.Side == caster.Side &&
            x.RulesetCharacter is RulesetCharacterMonster { IsDeadOrDyingOrUnconscious: false } monster &&
            monster.MonsterDefinition.Name.StartsWith(SummonBeastName) &&
            x.IsWithinRange(target, 1));

        if (beastNear)
        {
            advantageTrends.Add(new TrendInfo(
                -1, FeatureSourceType.Condition, _conditionBeastsOfIllOmen.Name, _conditionBeastsOfIllOmen));
        }
    }

    //
    // Strength of the Grave
    //

    private sealed class CustomBehaviorStrengthOfTheGrave(FeatureDefinitionPower powerStrengthOfTheGrave)
        : IOnReducedToZeroHpByEnemy, ICharacterBattleStartedListener, ICharacterBattleEndedListener
    {
        public void OnCharacterBattleStarted(GameLocationCharacter locationCharacter, bool surprise)
        {
            locationCharacter.RulesetActor.DamageReceived -= DamageReceivedHandler;
            locationCharacter.RulesetActor.DamageReceived += DamageReceivedHandler;
        }

        public void OnCharacterBattleEnded(GameLocationCharacter locationCharacter)
        {
            locationCharacter.RulesetActor.DamageReceived -= DamageReceivedHandler;
        }

        public IEnumerator HandleReducedToZeroHpByEnemy(
            GameLocationCharacter attacker,
            GameLocationCharacter defender,
            RulesetAttackMode attackMode,
            RulesetEffect activeEffect)
        {
            var rulesetDefender = defender.RulesetCharacter;
            var usablePower = PowerProvider.Get(powerStrengthOfTheGrave, rulesetDefender);

            if (rulesetDefender.GetRemainingUsesOfPower(usablePower) == 0)
            {
                yield break;
            }

            LastDamage.TryGetValue(rulesetDefender.Guid, out var damage);

            // DC 5 + the damage taken
            var outcome = rulesetDefender.MakeSimpleSavingThrow(
                AttributeDefinitions.Charisma, 5 + damage, powerStrengthOfTheGrave);

            LastDamage.Remove(rulesetDefender.Guid);

            if (outcome is not (RollOutcome.Success or RollOutcome.CriticalSuccess))
            {
                yield break;
            }

            // the use is only spent on a success
            rulesetDefender.UsePower(usablePower);
            rulesetDefender.LogCharacterUsedPower(powerStrengthOfTheGrave);

            var charisma = AttributeDefinitions.ComputeAbilityScoreModifier(
                rulesetDefender.TryGetAttributeValue(AttributeDefinitions.Charisma));
            var hitPoints = System.Math.Max(1, charisma + rulesetDefender.GetClassLevel(Sorcerer));

            defender.MyExecuteActionStabilizeAndStandUp(hitPoints);
        }

        private static void DamageReceivedHandler(
            RulesetActor rulesetActor,
            int damage,
            string receivedDamageType,
            ulong sourceGuid,
            RollInfo rollInfo)
        {
            LastDamage[rulesetActor.Guid] = damage;
        }
    }

    //
    // Shadow Walk
    //

    // only spaces in Dim Light or Darkness that the sorcerer can see (Darkvision from Eyes of the Dark counts)
    private sealed class FilterTargetingPositionShadowWalk : IFilterTargetingPosition
    {
        public IEnumerator ComputeValidPositions(CursorLocationSelectPosition cursorLocationSelectPosition)
        {
            yield return cursorLocationSelectPosition
                .MyComputeValidPositions(LocationDefinitions.LightingState.Bright, 24);
        }
    }
}
