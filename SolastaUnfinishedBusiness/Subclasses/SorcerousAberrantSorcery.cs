using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Classes;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Properties;
using TA;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.SpellDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper.FeatureDefinitionDamageAffinitys;

namespace SolastaUnfinishedBusiness.Subclasses;

// Aberrant Sorcery (2024 tabletop, Player's Handbook), Sorcerer subclass
[UsedImplicitly]
public sealed class SorcerousAberrantSorcery : AbstractSubclass
{
    private const string Name = "SorcerousAberrantSorcery";

    private static readonly Dictionary<ulong, int3> Origins = [];

    public SorcerousAberrantSorcery()
    {
        // LEVEL 03

        // Psionic Spells (the game lacks Arms of Hadar, Detect Thoughts, Hunger of Hadar, Sending, Summon Aberration
        // and Rary's Telepathic Bond, which are swapped for spells of the same level)

        var autoPreparedSpells = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create($"AutoPreparedSpells{Name}")
            .SetGuiPresentation(Category.Feature)
            .SetAutoTag("Origin")
            .SetSpellcastingClass(CharacterClassDefinitions.Sorcerer)
            .AddPreparedSpellGroup(3, Command, CalmEmotions, SeeInvisibility, SpellsContext.DissonantWhispers)
            .AddPreparedSpellGroup(5, Fear, HypnoticPattern)
            .AddPreparedSpellGroup(7, BlackTentacles, Confusion)
            .AddPreparedSpellGroup(9, DominatePerson, SpellsContext.Telekinesis)
            .AddToDB();

        var bonusCantripMindSliver = FeatureDefinitionBonusCantripsBuilder
            .Create($"BonusCantrip{Name}MindSliver")
            .SetGuiPresentationNoContent(true)
            .SetBonusCantrips(SpellsContext.MindSpike)
            .AddToDB();

        // Telepathic Speech (the telepathic connection is a condition on the creature, lasting a number of minutes
        // equal to your Sorcerer level)

        var conditionTelepathicLink = ConditionDefinitionBuilder
            .Create($"Condition{Name}TelepathicLink")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionBranded)
            .SetPossessive()
            .AddToDB();

        var powerTelepathicSpeech = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}TelepathicSpeech")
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

        powerTelepathicSpeech.AddCustomSubFeatures(new ModifyEffectDescriptionTelepathicSpeech(powerTelepathicSpeech));

        // LEVEL 06

        // Psionic Sorcery (Tier 2: one power per Psionic Spell that spends Sorcery Points equal to its level)

        var powerPsionicSorcery = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}PsionicSorcery")
            .SetGuiPresentation(Category.Feature, DominatePerson)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.SorceryPoints)
            .AddToDB();

        var psionicSpells = new (string key, SpellDefinition spell, int level)[]
        {
            ("Command", Command, 1),
            ("DissonantWhispers", SpellsContext.DissonantWhispers, 1),
            ("CalmEmotions", CalmEmotions, 2),
            ("SeeInvisibility", SeeInvisibility, 2),
            ("Fear", Fear, 3),
            ("HypnoticPattern", HypnoticPattern, 3),
            ("BlackTentacles", BlackTentacles, 4),
            ("Confusion", Confusion, 4),
            ("DominatePerson", DominatePerson, 5),
            ("Telekinesis", SpellsContext.Telekinesis, 5)
        };

        var subPowers = psionicSpells
            .Select(x => FeatureDefinitionPowerBuilder
                .Create($"Power{Name}PsionicSorcery{x.key}")
                .SetGuiPresentation(Category.Feature, x.spell)
                .SetUsesFixed(ActivationTime.Action, RechargeRate.SorceryPoints, x.level, 0)
                .SetExplicitAbilityScore(AttributeDefinitions.Charisma)
                .SetEffectDescription(EffectDescriptionBuilder.Create(x.spell.EffectDescription).Build())
                .AddToDB())
            .ToList();

        PowerBundle.RegisterPowerBundle(powerPsionicSorcery, true, subPowers);

        // Psychic Defenses

        var conditionAffinityFrightened = FeatureDefinitionConditionAffinityBuilder
            .Create(FeatureDefinitionConditionAffinitys.ConditionAffinityHalflingBrave,
                $"ConditionAffinity{Name}PsychicDefensesFrightened")
            .SetConditionType(ConditionDefinitions.ConditionFrightened)
            .AddToDB();

        var featureSetPsychicDefenses = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}PsychicDefenses")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(
                DamageAffinityPsychicResistance,
                FeatureDefinitionConditionAffinitys.ConditionAffinityElfFeyAncestryCharm,
                conditionAffinityFrightened)
            .AddToDB();

        // LEVEL 14

        // Revelation in Flesh (Tier 2: one Bonus Action power per alteration, each spending 1 Sorcery Point;
        // Aquatic Adaptation is not implemented as the game has no swim speed)

        var conditionInvisible = ConditionDefinitionBuilder
            .Create($"Condition{Name}SeeTheInvisible")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionSeeInvisibility)
            .SetPossessive()
            .AddFeatures(FeatureDefinitionSenses.SenseSeeInvisible12)
            .AddToDB();

        var conditionWormlike = ConditionDefinitionBuilder
            .Create($"Condition{Name}WormlikeMovement")
            .SetGuiPresentation(Category.Condition, ConditionDefinitions.ConditionFreedomOfMovement)
            .SetPossessive()
            .AddFeatures(FeatureDefinitionConditionAffinitys.ConditionAffinityRestrainedmmunity)
            .AddToDB();

        var revelations = new List<FeatureDefinitionPower>
        {
            BuildRevelation("GlisteningFlight", ConditionDefinitions.ConditionFlyingAdaptive, Fly),
            BuildRevelation("SeeTheInvisible", conditionInvisible, SeeInvisibility),
            BuildRevelation("WormlikeMovement", conditionWormlike, FreedomOfMovement)
        };

        var featureSetRevelation = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}RevelationInFlesh")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(revelations.ToArray())
            .AddToDB();

        // LEVEL 18

        // Warping Implosion (Tier 2: the creatures are not pulled towards the space you left)

        var effectImplosion = EffectDescriptionBuilder
            .Create(MistyStep.EffectDescription)
            .SetTargetingData(Side.All, RangeType.Distance, 24, TargetType.Position)
            .SetDurationData(DurationType.Instantaneous)
            .Build();

        // the blast and the pull are a hidden power used on the enemies next to the space you left, which is the
        // point they are pulled towards
        var powerImplosionBlast = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}WarpingImplosionBlast")
            .SetGuiPresentation(Category.Feature, DimensionDoor, hidden: true)
            .SetUsesFixed(ActivationTime.NoCost, RechargeRate.AtWill)
            .SetExplicitAbilityScore(AttributeDefinitions.Charisma)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetTargetingData(Side.Enemy, RangeType.Distance, 30, TargetType.Individuals, 20)
                    .SetSavingThrowData(false, AttributeDefinitions.Strength, true,
                        EffectDifficultyClassComputation.SpellCastingFeature)
                    .SetEffectForms(
                        EffectFormBuilder
                            .Create()
                            .SetDamageForm(DamageTypeForce, 3, DieType.D10)
                            .HasSavingThrow(EffectSavingThrowType.HalfDamage)
                            .Build(),
                        EffectFormBuilder
                            .Create()
                            .SetMotionForm(MotionForm.MotionType.DragToOrigin, 6)
                            .HasSavingThrow(EffectSavingThrowType.Negates)
                            .Build())
                    .SetParticleEffectParameters(Shatter)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, ForcePushOrDragFromEffectPoint.Marker)
            .AddToDB();

        var implosionBehavior = new WarpingImplosionBehavior(powerImplosionBlast);

        var powerImplosion = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}WarpingImplosion")
            .SetGuiPresentation(Category.Feature, DimensionDoor)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.LongRest)
            .SetExplicitAbilityScore(AttributeDefinitions.Charisma)
            .SetEffectDescription(effectImplosion)
            .AddCustomSubFeatures(implosionBehavior)
            .AddToDB();

        var powerImplosionRestore = FeatureDefinitionPowerBuilder
            .Create($"Power{Name}WarpingImplosionSorceryPoints")
            .SetGuiPresentation(Category.Feature, DimensionDoor)
            .SetUsesFixed(ActivationTime.Action, RechargeRate.SorceryPoints, 5, 0)
            .SetExplicitAbilityScore(AttributeDefinitions.Charisma)
            .SetEffectDescription(effectImplosion)
            .AddCustomSubFeatures(implosionBehavior)
            .AddToDB();

        var featureSetImplosion = FeatureDefinitionFeatureSetBuilder
            .Create($"FeatureSet{Name}WarpingImplosion")
            .SetGuiPresentation(Category.Feature)
            .AddFeatureSet(powerImplosion, powerImplosionRestore, powerImplosionBlast)
            .AddToDB();

        // MAIN

        Subclass = CharacterSubclassDefinitionBuilder
            .Create(Name)
            .SetGuiPresentation(Category.Subclass, Sprites.GetSprite(Name, Resources.SorcerousAberrantSorcery, 256))
            .AddFeaturesAtLevel(1, autoPreparedSpells, bonusCantripMindSliver, powerTelepathicSpeech)
            .AddFeaturesAtLevel(6, powerPsionicSorcery, featureSetPsychicDefenses)
            .AddFeaturesAtLevel(14, featureSetRevelation)
            .AddFeaturesAtLevel(18, featureSetImplosion)
            .AddToDB();
    }

    internal override CharacterClassDefinition Klass => CharacterClassDefinitions.Sorcerer;

    internal override CharacterSubclassDefinition Subclass { get; }

    internal override FeatureDefinitionSubclassChoice SubclassChoice =>
        FeatureDefinitionSubclassChoices.SubclassChoiceSorcerousOrigin;

    // ReSharper disable once UnassignedGetOnlyAutoProperty
    internal override DeityDefinition DeityDefinition { get; }

    private static FeatureDefinitionPower BuildRevelation(
        string key, ConditionDefinition condition, SpellDefinition particle, ConditionDefinition extra = null)
    {
        var forms = new List<EffectForm> { EffectFormBuilder.ConditionForm(condition) };

        if (extra != null)
        {
            forms.Add(EffectFormBuilder.ConditionForm(extra));
        }

        return FeatureDefinitionPowerBuilder
            .Create($"Power{Name}Revelation{key}")
            .SetGuiPresentation(Category.Feature, particle)
            .SetUsesFixed(ActivationTime.BonusAction, RechargeRate.SorceryPoints, 1, 0)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Minute, 10)
                    .SetTargetingData(Side.Ally, RangeType.Self, 0, TargetType.Self)
                    .SetEffectForms(forms.ToArray())
                    .SetParticleEffectParameters(particle)
                    .Build())
            .AddToDB();
    }

    private sealed class ModifyEffectDescriptionTelepathicSpeech(FeatureDefinitionPower power)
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
            effectDescription.durationParameter =
                character.GetClassLevel(CharacterClassDefinitions.Sorcerer);

            return effectDescription;
        }
    }

    private sealed class WarpingImplosionBehavior(FeatureDefinitionPower powerBlast)
        : IPowerOrSpellInitiatedByMe, IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellInitiatedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            Origins[action.ActingCharacter.Guid] = action.ActingCharacter.LocationPosition;

            yield break;
        }

        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            var attacker = action.ActingCharacter;
            var rulesetAttacker = attacker.RulesetCharacter;

            if (Gui.Battle == null || !Origins.TryGetValue(attacker.Guid, out var origin))
            {
                yield break;
            }

            Origins.Remove(attacker.Guid);

            var targets = Gui.Battle.AllContenders
                .Where(x => x.IsOppositeSide(attacker.Side) &&
                            x.RulesetActor is { IsDeadOrDyingOrUnconscious: false } &&
                            int3.Distance(x.LocationPosition, origin) <= 6)
                .ToArray();

            if (targets.Length == 0)
            {
                yield break;
            }

            var implementationService = ServiceRepository.GetService<IRulesetImplementationService>();
            var usablePower = PowerProvider.Get(powerBlast, rulesetAttacker);
            var actionParams = new CharacterActionParams(attacker, ActionDefinitions.Id.SpendPower)
            {
                StringParameter = powerBlast.Name,
                RulesetEffect = implementationService.InstantiateEffectPower(rulesetAttacker, usablePower, false),
                UsablePower = usablePower,
                targetCharacters = [.. targets]
            };

            actionParams.Positions.Add(origin);

            ServiceRepository.GetService<IGameLocationActionService>().ExecuteInstantSingleAction(actionParams);
        }
    }
}
