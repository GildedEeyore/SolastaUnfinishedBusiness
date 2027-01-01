using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Models;

namespace SolastaUnfinishedBusiness.Patches;

[UsedImplicitly]
public static class RestPreviewPatcher
{
    //BUGFIX: a simulated long rest (the rest screen's recovery list) changes nothing: the game's ApplyLongRest still
    // removes permanent temporary hit points, resets the knockout immunity count and ends every condition with a
    // LongRest special interruption when simulate is set, and adds nothing to the recovery list (RestPreviewContext).
    // Skipping it also covers RulesetCharacterHero.ApplyLongRest's base call.
    [HarmonyPatch(typeof(RulesetCharacter), nameof(RulesetCharacter.ApplyLongRest))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class RulesetCharacter_ApplyLongRest_Patch
    {
        [UsedImplicitly]
        public static bool Prefix(bool simulate)
        {
            return !RestPreviewContext.Guarded(simulate);
        }
    }

    //BUGFIX: a simulated short rest changes nothing: the game's ApplyShortRest ends every condition with a ShortRest
    // special interruption whether or not simulate is set, and does nothing else (RestPreviewContext).
    // Skipping it also covers the base calls of the hero's and the monster's overrides.
    [HarmonyPatch(typeof(RulesetCharacter), nameof(RulesetCharacter.ApplyShortRest))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class RulesetCharacter_ApplyShortRest_Patch
    {
        [UsedImplicitly]
        public static bool Prefix(bool simulate)
        {
            return !RestPreviewContext.Guarded(simulate);
        }
    }

    //BUGFIX: a simulated long rest changes nothing: the hero's override gives the attunement allowance back
    // (attunementCapital = 1) before its own simulate checks (RestPreviewContext)
    [HarmonyPatch(typeof(RulesetCharacterHero), nameof(RulesetCharacterHero.ApplyLongRest))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class RulesetCharacterHero_ApplyLongRest_Patch
    {
        [UsedImplicitly]
        public static bool Prefix(bool simulate)
        {
            return !RestPreviewContext.Guarded(simulate);
        }
    }

    //BUGFIX: a simulated short rest changes nothing: the hero's override gives the attunement allowance back
    // (attunementCapital = 1) before its own simulate check (RestPreviewContext)
    [HarmonyPatch(typeof(RulesetCharacterHero), nameof(RulesetCharacterHero.ApplyShortRest))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class RulesetCharacterHero_ApplyShortRest_Patch
    {
        [UsedImplicitly]
        public static bool Prefix(bool simulate)
        {
            return !RestPreviewContext.Guarded(simulate);
        }
    }
}
