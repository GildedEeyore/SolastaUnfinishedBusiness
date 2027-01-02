using System;
using System.Collections;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using static RuleDefinitions;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// Conjure Animals (2024): the pack is a spectral wolf creature that the caster moves like other summons. It can't
// attack. Enemies that end their turn next to it, or that the pack ends its own turn next to, make a Dexterity saving
// throw against the caster's spell save DC and take 3d10 slashing damage on a failure (+1d10 per slot level above 3).
public static partial class Tabletop2024Context
{
    private const string PackName = "ConjureAnimals2024Pack";
    private const int PackRange = 2;

    private static ConditionDefinition _conditionPackSaveDc;
    private static ConditionDefinition _conditionPackSlotLevel;
    private static FeatureDefinition _featurePackAura;

    private static MonsterDefinition BuildConjureAnimalsPack()
    {
        _conditionPackSaveDc = ConditionDefinitionBuilder
            .Create($"Condition{PackName}SaveDC")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetAmountOrigin(ConditionDefinition.OriginOfAmount.Fixed)
            .AddToDB();

        _conditionPackSlotLevel = ConditionDefinitionBuilder
            .Create($"Condition{PackName}SlotLevel")
            .SetGuiPresentationNoContent(true)
            .SetSilent(Silent.WhenAddedOrRemoved)
            .SetAmountOrigin(ConditionDefinition.OriginOfAmount.Fixed)
            .AddToDB();

        _featurePackAura = FeatureDefinitionBuilder
            .Create($"Feature{PackName}Aura")
            .SetGuiPresentation(Category.Feature)
            .AddCustomSubFeatures(new CharacterBeforeTurnEndListenerConjureAnimalsPack())
            .AddToDB();

        var featureInitiative = FeatureDefinitionBuilder
            .Create($"Feature{PackName}Initiative")
            .SetGuiPresentationNoContent(true)
            .AddCustomSubFeatures(ForceInitiativeToSummoner.Mark)
            .AddToDB();

        // the pack only moves: it can't make attacks of any kind
        var actionAffinityNoAttacks = FeatureDefinitionActionAffinityBuilder
            .Create($"ActionAffinity{PackName}NoAttacks")
            .SetGuiPresentationNoContent(true)
            .SetAllowedActionTypes(false, false, true, false, false, true)
            .SetForbiddenActions(
                ActionDefinitions.Id.AttackMain, ActionDefinitions.Id.AttackOff,
                ActionDefinitions.Id.AttackOpportunity, ActionDefinitions.Id.Dodge, ActionDefinitions.Id.Ready,
                ActionDefinitions.Id.HideMain, ActionDefinitions.Id.HideBonus, ActionDefinitions.Id.DashMain, ActionDefinitions.Id.DashBonus,
                ActionDefinitions.Id.Shove, ActionDefinitions.Id.ShoveBonus, ActionDefinitions.Id.DisengageMain, ActionDefinitions.Id.DisengageBonus)
            .AddToDB();

        var pack = MonsterDefinitionBuilder
            .Create(MonsterDefinitions.KindredSpiritWolf, PackName)
            .SetOrUpdateGuiPresentation(Category.Monster)
            .SetFeatures(
                featureInitiative, _featurePackAura, actionAffinityNoAttacks,
                FeatureDefinitionMoveModes.MoveModeMove6,
                FeatureDefinitionSenses.SenseNormalVision, FeatureDefinitionSenses.SenseDarkvision12,
                FeatureDefinitionDamageAffinitys.DamageAffinityPoisonImmunity,
                FeatureDefinitionDamageAffinitys.DamageAffinityPsychicImmunity)
            .SetArmorClass(15)
            .SetStandardHitPoints(30)
            .SetAlignment(MonsterDefinitionBuilder.NeutralAlignment)
            .SetCreatureTags(PackName)
            .SetChallengeRating(0)
            .NoExperienceGain()
            .SetDroppedLootDefinition(null)
            .SetFullyControlledWhenAllied(true)
            .SetDefaultFaction(FactionDefinitions.Party)
            .SetBestiaryEntry(BestiaryDefinitions.BestiaryEntry.None)
            .SetDungeonMakerPresence(MonsterDefinition.DungeonMaker.None)
            .AddToDB();

        pack.SizeDefinition = GetDefinition<CharacterSizeDefinition>("Large");

        return pack;
    }

    // stores the caster's spell save DC and the slot level on the pack when the spell is cast
    private sealed class PowerOrSpellFinishedByMeConjureAnimalsPack : IPowerOrSpellFinishedByMe
    {
        public IEnumerator OnPowerOrSpellFinishedByMe(CharacterActionMagicEffect action, BaseDefinition baseDefinition)
        {
            if (action is not CharacterActionCastSpell actionCastSpell)
            {
                yield break;
            }

            var activeSpell = actionCastSpell.ActiveSpell;
            var rulesetCaster = action.ActingCharacter.RulesetCharacter;
            var saveDc = activeSpell.SpellRepertoire?.SaveDC ??
                         rulesetCaster.SpellRepertoires.Select(x => x.SaveDC).DefaultIfEmpty(10).Max();
            var slotLevel = Math.Max(3, activeSpell.SlotLevel);

            foreach (var rulesetPack in EffectHelpers.GetSummonedCreatures(activeSpell)
                         .Where(x => x is RulesetCharacterMonster { MonsterDefinition.Name: PackName }))
            {
                foreach (var (condition, amount) in new[]
                         {
                             (_conditionPackSaveDc, saveDc), (_conditionPackSlotLevel, slotLevel)
                         })
                {
                    rulesetPack.InflictCondition(
                        condition.Name,
                        DurationType.Permanent,
                        0,
                        TurnOccurenceType.EndOfTurn,
                        AttributeDefinitions.TagEffect,
                        rulesetCaster.Guid,
                        rulesetCaster.CurrentFaction.Name,
                        1,
                        condition.Name,
                        amount,
                        0,
                        0);
                }
            }
        }
    }

    // the pack ends its turn: enemies of the caster next to it are cut
    private sealed class CharacterBeforeTurnEndListenerConjureAnimalsPack : ICharacterBeforeTurnEndListener
    {
        public void OnCharacterBeforeTurnEnded(GameLocationCharacter locationCharacter)
        {
            var battle = Gui.Battle;

            if (battle == null)
            {
                return;
            }

            foreach (var target in battle.AllContenders
                         .Where(x =>
                             x != locationCharacter &&
                             x.RulesetCharacter is { IsDeadOrDyingOrUnconscious: false } &&
                             x.IsWithinRange(locationCharacter, PackRange))
                         .ToArray())
            {
                CutByPack(locationCharacter, target);
            }
        }
    }

    // called at the start of each creature's turn in battle
    internal static void HandleConjureAnimalsPack(GameLocationCharacter character)
    {
        var battle = Gui.Battle;

        if (battle == null ||
            character.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false })
        {
            return;
        }

        foreach (var pack in battle.AllContenders
                     .Where(x =>
                         x != character &&
                         x.RulesetCharacter is RulesetCharacterMonster { MonsterDefinition.Name: PackName } &&
                         x.IsWithinRange(character, PackRange))
                     .ToArray())
        {
            CutByPack(pack, character);
        }
    }

    private static void CutByPack(GameLocationCharacter pack, GameLocationCharacter target)
    {
        var rulesetPack = pack.RulesetCharacter;
        var rulesetTarget = target.RulesetCharacter;

        if (!rulesetPack.TryGetConditionOfCategoryAndType(
                AttributeDefinitions.TagEffect, _conditionPackSaveDc.Name, out var conditionDc) ||
            !rulesetPack.TryGetConditionOfCategoryAndType(
                AttributeDefinitions.TagEffect, _conditionPackSlotLevel.Name, out var conditionLevel))
        {
            return;
        }

        var caster = EffectHelpers.GetCharacterByGuid(conditionDc.SourceGuid);

        // only the caster's enemies, and only while the caster still holds the spell
        if (caster == null ||
            !rulesetTarget.IsOppositeSide(caster.Side))
        {
            return;
        }

        var outcome = rulesetTarget.MakeSimpleSavingThrow(
            AttributeDefinitions.Dexterity, conditionDc.Amount, _featurePackAura, damageType: DamageTypeSlashing);

        if (outcome is RollOutcome.Success or RollOutcome.CriticalSuccess)
        {
            return;
        }

        var dice = 3 + Math.Max(0, conditionLevel.Amount - 3);
        var damage = 0;

        for (var i = 0; i < dice; i++)
        {
            damage += rulesetPack.RollDie(DieType.D10, RollContext.None, false, AdvantageType.None, out _, out _);
        }

        var currentHitPoints = rulesetTarget.CurrentHitPoints;

        rulesetTarget.SustainDamage(damage, DamageTypeSlashing, false, caster.Guid, null, out _);
        rulesetTarget.DamageSustained?.Invoke(
            rulesetTarget, damage, DamageTypeSlashing, true, currentHitPoints > damage, false);
        rulesetTarget.LogCharacterUsedFeature(_featurePackAura, "Feedback/&ConjureAnimalsPackDamage", extra:
        [
            (ConsoleStyleDuplet.ParameterType.Negative, damage.ToString())
        ]);
    }
}
