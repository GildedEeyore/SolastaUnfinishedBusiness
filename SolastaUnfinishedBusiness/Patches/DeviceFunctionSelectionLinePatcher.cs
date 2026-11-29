using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Models;
using UnityEngine;
using UnityEngine.UI;

namespace SolastaUnfinishedBusiness.Patches;

[UsedImplicitly]
public static class DeviceFunctionSelectionLinePatcher
{
    [HarmonyPatch(typeof(DeviceFunctionSelectionLine), nameof(DeviceFunctionSelectionLine.FilterRelevantFucntions))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class FilterRelevantFucntions_Patch
    {
        [UsedImplicitly]
        private static void Postfix(DeviceFunctionSelectionLine __instance)
        {
            //PATCH: hide extra functions that were added by Tabletop2024Context.Switch[Poisons/Potions]BonusAction
            __instance.relevantDeviceFunctions.RemoveAll(NeedsRemoval);
        }

        private static bool NeedsRemoval(RulesetDeviceFunction function)
        {
            var power = function.DeviceFunctionDescription?.FeatureDefinitionPower;

            return power != null && Tabletop2024Context.ItemBonusPowers.ContainsValue(power);
        }
    }

    [HarmonyPatch(typeof(DeviceFunctionSelectionLine), nameof(DeviceFunctionSelectionLine.Bind))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class Bind_Patch
    {
        private const int MinFunctionsToWrap = 6;
        private const int FallbackColumns = 4;

        [UsedImplicitly]
        private static void Postfix(DeviceFunctionSelectionLine __instance)
        {
            //PATCH: wraps the function boxes of devices with many functions (Staff of Power, Staff of the Magi)
            //onto several rows so the last ones (Wall of Force, etc.) don't run off the side of the screen
            var table = __instance.functionsTable;

            if (!table)
            {
                return;
            }

            var count = 0;

            for (var i = 0; i < table.childCount; i++)
            {
                if (table.GetChild(i).gameObject.activeSelf)
                {
                    count++;
                }
            }

            if (count < MinFunctionsToWrap)
            {
                return;
            }

            var prefab = __instance.deviceFunctionPrefab;
            var cell = prefab ? prefab.GetComponent<RectTransform>().rect.size : Vector2.zero;

            if (cell.x < 10 || cell.y < 10)
            {
                cell = table.GetChild(0).GetComponent<RectTransform>().rect.size;
            }

            if (cell.x < 10 || cell.y < 10)
            {
                return;
            }

            var spacing = new Vector2(4, 4);

            if (table.TryGetComponent<HorizontalOrVerticalLayoutGroup>(out var oldGroup))
            {
                spacing = new Vector2(oldGroup.spacing, 4);
                Object.DestroyImmediate(oldGroup);
            }

            if (!table.TryGetComponent<GridLayoutGroup>(out var grid))
            {
                grid = table.gameObject.AddComponent<GridLayoutGroup>();
            }

            var width = table.GetComponent<RectTransform>().rect.width;
            var columns = width > cell.x ? Mathf.FloorToInt((width + spacing.x) / (cell.x + spacing.x)) : FallbackColumns;

            columns = Mathf.Clamp(columns, 1, count);

            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.cellSize = cell;
            grid.spacing = spacing;

            var rows = Mathf.CeilToInt(count / (float)columns);
            var height = (rows * cell.y) + ((rows - 1) * spacing.y);

            if (!table.TryGetComponent<LayoutElement>(out var element))
            {
                element = table.gameObject.AddComponent<LayoutElement>();
            }

            element.minHeight = height;
            element.preferredHeight = height;

            var line = __instance.GetComponent<RectTransform>();

            if (!line.TryGetComponent<LayoutElement>(out var lineElement))
            {
                lineElement = line.gameObject.AddComponent<LayoutElement>();
            }

            lineElement.minHeight = Mathf.Max(lineElement.minHeight, height);
            lineElement.preferredHeight = Mathf.Max(lineElement.preferredHeight, height);

            LayoutRebuilder.ForceRebuildLayoutImmediate(line);
        }
    }
}
