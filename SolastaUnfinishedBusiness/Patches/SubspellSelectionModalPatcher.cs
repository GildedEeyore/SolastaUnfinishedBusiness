using System;
using System.Collections.Generic;
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.Helpers;
using SolastaUnfinishedBusiness.Behaviors.Specific;
using UnityEngine;
using UnityEngine.UI;

namespace SolastaUnfinishedBusiness.Patches;

[UsedImplicitly]
public static class SubspellSelectionModalPatcher
{
    [HarmonyPatch(typeof(SubspellSelectionModal), nameof(SubspellSelectionModal.OnActivate))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class OnActivate_Patch
    {
        [UsedImplicitly]
        public static bool Prefix(SubspellSelectionModal __instance, int index)
        {
            //PATCH: customizes subspell activation for upcasted elemental/fey
            return UpcastConjureElementalAndFey.CheckSubSpellActivated(__instance, index);
        }
    }

    [HarmonyPatch(typeof(SubspellSelectionModal), nameof(SubspellSelectionModal.Bind))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [HarmonyPatch([
        typeof(SpellDefinition), typeof(RulesetCharacter), typeof(RulesetSpellRepertoire),
        typeof(SpellsByLevelBox.SpellCastEngagedHandler), typeof(int), typeof(RectTransform)
    ])]
    [UsedImplicitly]
    public static class Bind_Patch
    {
        [NotNull]
        [UsedImplicitly]
        public static IEnumerable<CodeInstruction> Transpiler([NotNull] IEnumerable<CodeInstruction> instructions)
        {
            //PATCH: replaces available subspell list with additional higher level elemental/fey
            var subspellsListMethod = typeof(SpellDefinition).GetMethod("get_SubspellsList");
            var getSpellList =
                new Func<SpellDefinition, int, List<SpellDefinition>>(UpcastConjureElementalAndFey.SubspellsList)
                    .Method;

            return instructions.ReplaceCalls(subspellsListMethod, "SubspellSelectionModal.Bind",
                new CodeInstruction(OpCodes.Ldarg, 5),
                new CodeInstruction(OpCodes.Call, getSpellList));
        }
    }

    // a long list (Wish) is taller than the screen: lay it out in several columns and keep it on screen
    private const int MaxRowsPerColumn = 11;

    [HarmonyPatch(typeof(SubspellSelectionModal), nameof(SubspellSelectionModal.Bind))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [HarmonyPatch([
        typeof(SpellDefinition), typeof(RulesetCharacter), typeof(RulesetSpellRepertoire),
        typeof(SpellsByLevelBox.SpellCastEngagedHandler), typeof(int), typeof(RectTransform)
    ])]
    [UsedImplicitly]
    public static class BindColumns_Patch
    {
        [UsedImplicitly]
        public static void Postfix(SubspellSelectionModal __instance)
        {
            //PATCH: spreads a long subspell list over several columns so it fits on the screen
            var table = __instance.subspellsTable;
            var count = 0;

            for (var i = 0; i < table.childCount; i++)
            {
                if (table.GetChild(i).gameObject.activeSelf)
                {
                    count++;
                }
            }

            if (count <= MaxRowsPerColumn)
            {
                // a short list after a long one (the window is reused): back to a single column
                var existingGrid = table.GetComponent<GridLayoutGroup>();

                if (existingGrid != null)
                {
                    existingGrid.constraintCount = Mathf.Max(count, 1);
                }

                return;
            }

            var columns = Mathf.CeilToInt(count / (float)MaxRowsPerColumn);
            var rows = Mathf.CeilToInt(count / (float)columns);
            var tableRect = table.GetComponent<RectTransform>();
            var vertical = table.GetComponent<VerticalLayoutGroup>();
            var grid = table.GetComponent<GridLayoutGroup>();

            if (grid == null)
            {
                RectOffset padding = null;
                var spacing = 0f;

                if (vertical != null)
                {
                    padding = vertical.padding;
                    spacing = vertical.spacing;
                    UnityEngine.Object.DestroyImmediate(vertical);
                }

                grid = table.gameObject.AddComponent<GridLayoutGroup>();
                grid.padding = padding ?? new RectOffset();
                grid.spacing = new Vector2(spacing, spacing);
            }

            // every row keeps the size of the first visible entry
            var cell = new Vector2(0f, 0f);

            for (var i = 0; i < table.childCount; i++)
            {
                var child = table.GetChild(i);

                if (!child.gameObject.activeSelf)
                {
                    continue;
                }

                var rect = child.GetComponent<RectTransform>();

                cell = new Vector2(
                    rect.rect.width > 1f ? rect.rect.width : Mathf.Max(LayoutUtility.GetPreferredWidth(rect), 380f),
                    rect.rect.height > 1f ? rect.rect.height : Mathf.Max(LayoutUtility.GetPreferredHeight(rect), 40f));

                break;
            }

            grid.cellSize = cell;
            grid.startAxis = GridLayoutGroup.Axis.Vertical;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            grid.constraintCount = rows;

            LayoutRebuilder.ForceRebuildLayoutImmediate(tableRect);
            KeepOnScreen(__instance);
            __instance.StartCoroutine(KeepOnScreenNextFrame(__instance));
        }

        private static IEnumerator KeepOnScreenNextFrame(SubspellSelectionModal modal)
        {
            yield return null;

            if (modal != null && modal.gameObject.activeInHierarchy)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(modal.mainPanel.RectTransform);
                KeepOnScreen(modal);
            }
        }

        private static void KeepOnScreen(SubspellSelectionModal modal)
        {
            var panel = modal.mainPanel.RectTransform;
            var corners = new Vector3[4];

            panel.GetWorldCorners(corners);

            var canvas = panel.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;
            var bottomLeft = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var topRight = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            var screenWidth = topRight.x - bottomLeft.x;

            if (screenWidth < 1f)
            {
                return;
            }

            // world units per screen pixel
            var ratio = (corners[2].x - corners[0].x) / screenWidth;
            const float Margin = 10f;
            var dx = 0f;
            var dy = 0f;

            if (topRight.y > Screen.height - Margin)
            {
                dy = (Screen.height - Margin) - topRight.y;
            }
            else if (bottomLeft.y < Margin)
            {
                dy = Margin - bottomLeft.y;
            }

            if (topRight.x > Screen.width - Margin)
            {
                dx = (Screen.width - Margin) - topRight.x;
            }
            else if (bottomLeft.x < Margin)
            {
                dx = Margin - bottomLeft.x;
            }

            if (dx == 0f && dy == 0f)
            {
                return;
            }

            panel.position += new Vector3(dx * ratio, dy * ratio, 0f);
        }
    }

    [HarmonyPatch(typeof(SubspellSelectionModal), nameof(SubspellSelectionModal.Bind))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [HarmonyPatch([
        typeof(RulesetItemDevice), typeof(RulesetDeviceFunction), typeof(GuiCharacter),
        typeof(UsableDeviceFunctionBox.DeviceFunctionEngagedHandler), typeof(RectTransform)
    ])]
    [UsedImplicitly]
    public static class BindDevice_Patch
    {
        [NotNull]
        [UsedImplicitly]
        public static IEnumerable<CodeInstruction> Transpiler([NotNull] IEnumerable<CodeInstruction> instructions)
        {
            //PATCH: only lists the subspells for the level a scroll or other device casts at (Summon Elemental, etc.)
            var subspellsListMethod = typeof(SpellDefinition).GetMethod("get_SubspellsList");
            var getSpellList =
                new Func<SpellDefinition, List<SpellDefinition>>(UpcastConjureElementalAndFey.DeviceSubspellsList)
                    .Method;

            return instructions.ReplaceCalls(subspellsListMethod, "SubspellSelectionModal.BindDevice",
                new CodeInstruction(OpCodes.Call, getSpellList));
        }
    }
}
