using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Backgrounds;
using SolastaUnfinishedBusiness.CustomUI;

namespace SolastaUnfinishedBusiness.Patches;

[UsedImplicitly]
public static class FeatItemPatcher
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<FeatItem, RulesetCharacterHero> Heroes =
        new();

    private static bool _refreshing;

    // the feat the 2024 background grants can't also be picked on the race (Human Versatile) pool
    internal static bool IsBackgroundFeatOnRacePool(string stageTag, RulesetCharacterHero hero, FeatDefinition feat)
    {
        return hero != null &&
               !string.IsNullOrEmpty(stageTag) &&
               stageTag.Contains(AttributeDefinitions.TagRace) &&
               Backgrounds2024.IsBackgroundFeat(hero.BackgroundDefinition, feat);
    }

    [HarmonyPatch(typeof(FeatItem), nameof(FeatItem.Refresh))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class Refresh_Patch
    {
        [UsedImplicitly]
        public static void Postfix(
            FeatItem __instance,
            object[] __args)
        {
            var interactiveMode = (ProficiencyBaseItem.InteractiveMode)__args[0];
            var poolType = (HeroDefinitions.PointsPoolType)__args[1];
            var disabledMode = (ProficiencyBaseItem.DisabledMode)__args[2];

            //PATCH: Human Versatile can pick any Origin feat except the one the 2024 background already grants
            if (_refreshing ||
                interactiveMode == ProficiencyBaseItem.InteractiveMode.Disabled ||
                interactiveMode == ProficiencyBaseItem.InteractiveMode.Static ||
                !Heroes.TryGetValue(__instance, out var hero) ||
                __instance.GuiFeatDefinition == null ||
                !IsBackgroundFeatOnRacePool(__instance.StageTag, hero, __instance.GuiFeatDefinition.FeatDefinition))
            {
                return;
            }

            _refreshing = true;
            __instance.Refresh(ProficiencyBaseItem.InteractiveMode.Disabled, poolType, disabledMode);
            _refreshing = false;
        }
    }

    [HarmonyPatch(typeof(FeatItem), nameof(FeatItem.Bind))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class Bind_Patch
    {
        [UsedImplicitly]
        public static bool Prefix(
            FeatItem __instance,
            RulesetCharacterHero inspectedCharacter,
            FeatDefinition featDefinition,
            ProficiencyBaseItem.OnItemClickedHandler onItemClicked,
            ProficiencyBaseItem.OnItemHoverChangedHandler onItemHoverChanged,
            bool flexibleWidth)
        {
            Heroes.Remove(__instance);
            Heroes.Add(__instance, inspectedCharacter);

            var group = featDefinition.GetFirstSubFeatureOfType<IGroupedFeat>();

            if (group == null)
            {
                return true;
            }

            __instance.GuiFeatDefinition = ServiceRepository.GetService<IGuiWrapperService>()
                .GetGuiFeatDefinition(featDefinition.Name);
            __instance.Bind(
                inspectedCharacter,
                featDefinition,
                _ =>
                {
                    var selector = SubFeatSelectionModal.Get();

                    selector.Cancel();
                    selector.Bind(inspectedCharacter, __instance, featDefinition, group, onItemClicked,
                        __instance.RectTransform);
                    selector.Show();
                },
                flexibleWidth);
            __instance.GuiFeatDefinition.SetupTooltip(__instance.Tooltip, inspectedCharacter);
            __instance.OnItemHoverChanged = onItemHoverChanged;
            SubFeatSelectionModal.SetColor(__instance, SubFeatSelectionModal.HeaderColor);

            return false;
        }
    }

    [HarmonyPatch(typeof(FeatItem), nameof(FeatItem.Unbind))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class Unbind_Patch
    {
        [UsedImplicitly]
        public static void Prefix(FeatItem __instance)
        {
            //PATCH: sets FeatItem's color back to default
            SubFeatSelectionModal.SetColor(__instance, SubFeatSelectionModal.DefaultColor);
        }
    }
}
