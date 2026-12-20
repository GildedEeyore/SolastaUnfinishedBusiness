using SolastaUnfinishedBusiness.Api.GameExtensions;
using System.Collections.Generic;
using System.Linq;

namespace SolastaUnfinishedBusiness.Behaviors;

// Incorporeal Movement and Ghostly Flight: move through creatures as if they were Difficult Terrain.
// The game's pathfinding asks RulesetCharacter.CanMoveThroughEnemy whether a character can walk through an enemy, which
// otherwise depends on a size difference, so conditions registered here make that answer yes (see
// RulesetCharacterPatcher.CanMoveThroughEnemy_Patch). Allies can already be walked through.
// Deviation: ending the move inside a creature is not possible in the game, so the 1d10 Force damage never applies.
internal static class IncorporealMovement
{
    private static readonly HashSet<string> ConditionNames = [];

    internal static void Register(string conditionName)
    {
        ConditionNames.Add(conditionName);
    }

    internal static bool IsIncorporeal(RulesetCharacter character)
    {
        return ConditionNames.Count > 0 &&
               character != null &&
               ConditionNames.Any(x => character.HasConditionOfType(x));
    }
}
