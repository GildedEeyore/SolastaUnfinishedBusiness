using System;
using System.Collections.Generic;
using SolastaUnfinishedBusiness.Interfaces;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;
using TA;

namespace SolastaUnfinishedBusiness.Behaviors;

// Antilife Shell: creatures other than Constructs and Undead can't willingly move into the 10-foot aura around the
// caster (see GameLocationPositioningManagerPatcher). Anything already inside the aura can stay or leave.
internal sealed class AntilifeShellContext : IOnConditionAddedOrRemoved
{
    internal const string ConditionName = "ConditionAntilifeShell";

    private const int AuraRadius = 2;

    private static readonly HashSet<GameLocationCharacter> Bearers = [];

    internal static AntilifeShellContext Marker { get; } = new();

    public void OnConditionAdded(RulesetCharacter target, RulesetCondition rulesetCondition)
    {
        var bearer = GameLocationCharacter.GetFromActor(target);

        if (bearer != null)
        {
            Bearers.Add(bearer);
        }
    }

    public void OnConditionRemoved(RulesetCharacter target, RulesetCondition rulesetCondition)
    {
        var bearer = GameLocationCharacter.GetFromActor(target);

        if (bearer != null)
        {
            Bearers.Remove(bearer);
        }
    }

    internal static bool IsBlocked(GameLocationCharacter character, int3 position)
    {
        if (Bearers.Count == 0 ||
            character?.RulesetCharacter is not { } rulesetCharacter ||
            rulesetCharacter is RulesetCharacterEffectProxy ||
            rulesetCharacter.CharacterFamily == CharacterFamilyDefinitions.Undead.Name ||
            rulesetCharacter.CharacterFamily == CharacterFamilyDefinitions.Construct.Name)
        {
            return false;
        }

        foreach (var bearer in Bearers)
        {
            if (bearer == character ||
                bearer.RulesetCharacter == null ||
                !bearer.RulesetCharacter.HasConditionOfType(ConditionName))
            {
                continue;
            }

            if (IsInAura(bearer.LocationPosition, position) &&
                !IsInAura(bearer.LocationPosition, character.LocationPosition))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsInAura(int3 center, int3 position)
    {
        return Math.Max(
                   Math.Abs(center.x - position.x),
                   Math.Max(Math.Abs(center.y - position.y), Math.Abs(center.z - position.z))) <= AuraRadius;
    }
}
