using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using static ActionDefinitions;

namespace SolastaUnfinishedBusiness.Behaviors;

internal interface IAttackReplaceWithCantrip;

// two attacks of the Attack action can be replaced with a level 1 or 2 spell (Eldritch Knight's Improved War Magic)
internal interface IAttackReplaceWithSpell;

internal static class ReplaceAttackWithCantrip
{
    private const int MaxReplacingSpellLevel = 2;

    // attacks of the current Attack action that are left and can be traded for a spell
    internal static bool CanReplaceTwoAttacks(GameLocationCharacter character)
    {
        return character.RulesetCharacter != null &&
               character.RulesetCharacter.HasSubFeatureOfType<IAttackReplaceWithSpell>() &&
               character.UsedMainAttacks > 0 &&
               character.GetAllowedMainAttacks() - character.UsedMainAttacks >= 2;
    }

    // level cap of the spells that can be cast right after an attack
    internal static void LimitSpellLevel(RulesetCharacterHero hero, ref int maxSpellLevel)
    {
        if (Gui.Battle == null ||
            maxSpellLevel <= MaxReplacingSpellLevel ||
            !hero.HasSubFeatureOfType<IAttackReplaceWithSpell>())
        {
            return;
        }

        var character = GameLocationCharacter.GetFromActor(hero);

        if (character == null || !character.IsMyTurn() || !CanReplaceTwoAttacks(character))
        {
            return;
        }

        maxSpellLevel = MaxReplacingSpellLevel;
    }

    internal static void AllowCastDuringMainAttack(
        GameLocationCharacter character,
        Id actionId,
        ActionScope scope,
        ref ActionStatus result)
    {
        if (scope != ActionScope.Battle ||
            actionId != Id.CastMain ||
            character.UsedMainCantrip ||
            character.UsedMainAttacks == 0 ||
            result != ActionStatus.NoLongerAvailable ||
            (!character.RulesetCharacter.HasSubFeatureOfType<IAttackReplaceWithCantrip>() &&
             !CanReplaceTwoAttacks(character)))
        {
            return;
        }

        result = ActionStatus.Available;
    }

    internal static void AllowAttacksAfterCantrip(
        GameLocationCharacter character,
        CharacterActionParams actionParams,
        ActionScope scope,
        int usedMainAttacksBefore)
    {
        if (scope != ActionScope.Battle ||
            actionParams.ActionDefinition.Id != Id.CastMain ||
            actionParams.activeEffect is not RulesetEffectSpell spellEffect)
        {
            return;
        }

        var attacksReplaced = 1;

        if (spellEffect.SpellDefinition.SpellLevel > 0)
        {
            // a level 1 or 2 spell cast after an attack takes the place of two attacks
            if (usedMainAttacksBefore == 0 ||
                spellEffect.SpellDefinition.SpellLevel > MaxReplacingSpellLevel ||
                spellEffect.SpellDefinition.castingTime != RuleDefinitions.ActivationTime.Action ||
                !character.RulesetCharacter.HasSubFeatureOfType<IAttackReplaceWithSpell>())
            {
                return;
            }

            attacksReplaced = 2;
        }
        else if (!character.RulesetCharacter.HasSubFeatureOfType<IAttackReplaceWithCantrip>())
        {
            return;
        }

        var attackMode = actionParams.attackMode;
        var rulesetCharacter = character.RulesetCharacter;

        character.HandleMonkMartialArts();

        // only mark has attacked if not an attack after magic effect
        if (attackMode == null ||
            !attackMode.AttackTags.Contains(AttackAfterMagicEffect.AttackAfterMagicEffectTag))
        {
            character.HasAttackedSinceLastTurn = true;
        }

        character.UsedMainAttacks += attacksReplaced;
        rulesetCharacter.ExecutedAttacks += attacksReplaced;

        //how many attacks last action allowed?
        var rank = character.currentActionRankByType[ActionType.Main] - 1;
        var maxAttacks = character.GetAllowedMainAttacksForRank(rank);

        if (character.UsedMainAttacks < maxAttacks)
        {
            character.currentActionRankByType[ActionType.Main]--;
        }
        else
        {
            character.UsedMainAttacks = 0;
        }
    }
}
