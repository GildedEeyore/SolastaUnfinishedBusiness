using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Spells;
using UnityEngine;

namespace SolastaUnfinishedBusiness.Patches;

[UsedImplicitly]
public static class SlotRecoveryModalPatcher
{
    //Mordenkainen's Lucubration recovers at most 2 slots and the Spell-Refueling Ring 1
    private static bool TryGetSlotLimit(string effectSourceName, out int limit)
    {
        if (effectSourceName == SpellBuilders.MordenkainensLucubrationName)
        {
            limit = SpellBuilders.MordenkainensLucubrationMaxSlots;

            return true;
        }

        if (effectSourceName == ExtraMagicItemsContext.SpellRefuelingRingName)
        {
            limit = 1;

            return true;
        }

        limit = 0;

        return false;
    }

    [HarmonyPatch(typeof(SlotRecoveryModal), nameof(SlotRecoveryModal.ShowSlotRecovery))]
    internal static class ShowSlotRecovery_Patch
    {
        [UsedImplicitly]
        public static void Prefix(SlotRecoveryModal __instance,
            RulesetCharacter caster,
            string effectName,
            RulesetSpellRepertoire repertoire,
            int slotsCapital,
            ref int maxSlotLevel)
        {
            if (caster.IsSpellPointsEnabled())
            {
                maxSlotLevel = 1;
            }
        }
    }

    //PATCH: Mordenkainen's Lucubration limits the slots to 2 so the unspent capital warning doesn't apply
    [HarmonyPatch(typeof(SlotRecoveryModal), nameof(SlotRecoveryModal.OnRecoverCb))]
    internal static class OnRecoverCb_Patch
    {
        [UsedImplicitly]
        public static bool Prefix(SlotRecoveryModal __instance)
        {
            if (!TryGetSlotLimit(__instance.effectSourceName, out _))
            {
                return true;
            }

            __instance.DoRecover();

            return false;
        }
    }

    //PATCH: Mordenkainen's Lucubration limits the slots to 2 so the auto button keeps only the 2 highest
    [HarmonyPatch(typeof(SlotRecoveryModal), nameof(SlotRecoveryModal.DoRecover))]
    internal static class DoRecover_Patch
    {
        [UsedImplicitly]
        public static void Prefix(SlotRecoveryModal __instance)
        {
            if (!TryGetSlotLimit(__instance.effectSourceName, out var left))
            {
                return;
            }

            foreach (var level in __instance.recoveredSlots.Keys.OrderByDescending(x => x).ToArray())
            {
                var keep = Math.Min(left, __instance.recoveredSlots[level]);

                left -= keep;
                __instance.recoveredSlots[level] = keep;
            }
        }
    }

    [HarmonyPatch(typeof(SlotRecoveryModal), nameof(SlotRecoveryModal.Refresh))]
    internal static class Refresh_Patch
    {
        [UsedImplicitly]
        public static IEnumerable<CodeInstruction> Transpiler([NotNull] IEnumerable<CodeInstruction> code)
        {
            var oldMethod = typeof(SlotRecoveryItem).GetMethod(nameof(SlotRecoveryItem.Bind));
            var newMethod =
                typeof(Refresh_Patch).GetMethod(nameof(BindX), BindingFlags.NonPublic | BindingFlags.Static);


            return code.ReplaceCalls(oldMethod, "SlotRecoveryModal.Refresh",
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Call, newMethod));
        }

        private static void BindX(SlotRecoveryItem item,
            int slotLevel,
            int remainingSlots,
            int maxSlots,
            bool available,
            int recoveredSlots,
            string failure,
            SlotRecoveryItem.SlotRecoveredHandler slotSelected,
            RectTransform tooltipAnchor,
            SlotRecoveryModal modal
        )
        {
            var caster = modal.caster;

            //PATCH: Mordenkainen's Lucubration recovers at most 2 slots
            if (available &&
                TryGetSlotLimit(modal.effectSourceName, out var slotLimit) &&
                modal.recoveredSlots.Values.Sum() >= slotLimit)
            {
                available = false;
                failure = modal.effectSourceName == SpellBuilders.MordenkainensLucubrationName
                    ? "Failure/&FailureLucubrationSlotLimit"
                    : "Failure/&FailureSpellRefuelingSlotLimit";
            }

            if (!caster.IsSpellPointsEnabled())
            {
                item.Bind(slotLevel, remainingSlots, maxSlots, available, recoveredSlots, failure, slotSelected,
                    tooltipAnchor);
                return;
            }

            var maxPoints = caster.GetMaxSpellPoints();
            var remainingPoints = caster.GetRemainingSpellPoints();
            var cost = SpellPointsContext.SpellCostByLevel[slotLevel];
            maxSlots = modal.slotsCapital;
            remainingSlots = 0;

            available = false;
            if (remainingPoints + recoveredSlots * cost >= maxPoints)
                failure = "Failure/&FailureSlotsOfLevelFull";
            else if (modal.currentCapital == 0)
                failure = "Failure/&FailureSpentCapital";
            else
                available = true;

            item.Bind(slotLevel, remainingSlots, maxSlots, available, recoveredSlots, failure, slotSelected,
                tooltipAnchor);
        }
    }
}
