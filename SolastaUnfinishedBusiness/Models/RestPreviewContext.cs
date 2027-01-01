using static RuleDefinitions;

namespace SolastaUnfinishedBusiness.Models;

/// <summary>
///     Keeps a simulated rest from changing the hero it is simulated on.
///     The rest screen lists what a rest will recover by running RulesetCharacter.ApplyRest with simulate set on the live
///     party heroes (RestModuleRecoverFeatures.Bind at the BeforeRest stage), on each computer whenever that player's
///     rest screen is built. ApplyRest guards most of its changes with simulate, but the game still:
///     - recharges every invocation that recharges on a long rest (ApplyRest IL_0089-00b1);
///     - in RulesetCharacter.ApplyLongRest, removes temporary hit points of a permanent-duration condition, resets the
///       knockout immunity count and ends every condition with a LongRest special interruption (IL_0028-006c);
///     - in RulesetCharacter.ApplyShortRest, ends every condition with a ShortRest special interruption (IL_0000-0004);
///     - in RulesetCharacterHero.ApplyLongRest and ApplyShortRest, gives the attunement allowance back
///       (attunementCapital = 1, before their own simulate checks).
///     A preview opened and cancelled therefore took those away early, and in multiplayer did so on one computer only:
///     ending Eldritch Versatility, for one, makes the mod create its power and condition again, which uses two new
///     object ids on that computer only, and the game desyncs. The patches that call into this class skip those
///     changes for a simulated rest. A real rest (simulate false) runs unchanged, and the recovery list is unchanged as
///     none of these steps adds to it.
/// </summary>
internal static class RestPreviewContext
{
    // true when a simulated rest must leave the hero alone
    internal static bool Guarded(bool simulate)
    {
        return simulate;
    }

    // Replaces ApplyRest's call to RulesetInvocation.Recharge through the ApplyRest transpiler: a simulated rest
    // leaves the invocation's used flag as it is.
    internal static void RechargeInvocation(RulesetInvocation invocation, bool simulate)
    {
        if (Guarded(simulate))
        {
            return;
        }

        invocation.Recharge();
    }
}
