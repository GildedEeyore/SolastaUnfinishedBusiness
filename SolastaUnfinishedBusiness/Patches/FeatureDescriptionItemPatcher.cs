using System;
using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.Helpers;

namespace SolastaUnfinishedBusiness.Patches;

[UsedImplicitly]
public static class FeatureDescriptionItemPatcher
{
    //PATCH: Disables choices dropdown for features already taken on previous levels (MULTICLASS)
    [HarmonyPatch(typeof(FeatureDescriptionItem), nameof(FeatureDescriptionItem.Bind))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class Bind_Patch
    {
        [UsedImplicitly]
        public static void Postfix([NotNull] FeatureDescriptionItem __instance)
        {
            var hero = Global.LevelUpHero;

            if (hero == null)
            {
                return;
            }

            var isClassSelectionStage = LevelUpHelper.IsClassSelectionStage(hero);

            if (!isClassSelectionStage)
            {
                return;
            }

            __instance.choiceDropdown.gameObject.SetActive(false);
        }

        //BUGFIX: an exception here raises the instability warning on level up; log the offending feature instead
        [UsedImplicitly]
        public static Exception Finalizer(Exception __exception, FeatureDescriptionItem __instance)
        {
            if (__exception != null)
            {
                var name = __instance.Feature ? __instance.Feature.Name : "unknown";

                Main.Error($"FeatureDescriptionItem.Bind failed on {name}: {__exception}");
            }

            return null;
        }
    }
}
