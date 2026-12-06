using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api;
using SolastaUnfinishedBusiness.Api.Helpers;
using UnityEngine;
using UnityEngine.UI;

namespace SolastaUnfinishedBusiness.Patches;

[UsedImplicitly]
public static class ArchetypesPreviewModalPatcher
{
    [HarmonyPatch(typeof(ArchetypesPreviewModal), nameof(ArchetypesPreviewModal.Refresh))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class Refresh_Patch
    {
        //PATCH: filters out on subclass display features already taken (MULTICLASS)
        private static int Level([NotNull] FeatureUnlockByLevel featureUnlockByLevel)
        {
            var hero = Global.LevelUpHero;

            if (hero == null)
            {
                return featureUnlockByLevel.Level;
            }

            var isLevelingUp = LevelUpHelper.IsLevelingUp(hero);
            var selectedClass = LevelUpHelper.GetSelectedClass(hero);

            if (selectedClass
                && isLevelingUp
                && hero.ClassesAndLevels.TryGetValue(selectedClass, out var levels)
                && featureUnlockByLevel.Level <= levels + 1)
            {
                return int.MaxValue;
            }

            return featureUnlockByLevel.Level;
        }

        [NotNull]
        [UsedImplicitly]
        public static IEnumerable<CodeInstruction> Transpiler([NotNull] IEnumerable<CodeInstruction> instructions)
        {
            var levelMethod = typeof(FeatureUnlockByLevel).GetMethod("get_Level");
            var myLevelMethod = new Func<FeatureUnlockByLevel, int>(Level).Method;

            return instructions.ReplaceCalls(levelMethod, "ArchetypesPreviewModal.Refresh",
                new CodeInstruction(OpCodes.Call, myLevelMethod));
        }
    }

    [HarmonyPatch(typeof(ArchetypesPreviewModal), nameof(ArchetypesPreviewModal.Show))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class Show_Patch
    {
        [UsedImplicitly]
        public static void Prefix(ArchetypesPreviewModal __instance, ref List<string> subclasses)
        {
            //PATCH: only presents the subclass already taken if one was already selected for this class (MULTICLASS)
            var hero = Global.LevelUpHero;

            if (hero != null)
            {
                var selectedClass = LevelUpHelper.GetSelectedClass(hero);

                if (selectedClass
                    && hero.ClassesAndSubclasses.TryGetValue(selectedClass, out var characterSubclassDefinition))
                {
                    subclasses = [characterSubclassDefinition.Name];
                }
            }

            //PATCH: sort subclasses
            subclasses.Sort((left, right) =>
                string.Compare(
                    DatabaseHelper.GetDefinition<CharacterSubclassDefinition>(left).FormatTitle(),
                    DatabaseHelper.GetDefinition<CharacterSubclassDefinition>(right).FormatTitle(),
                    StringComparison.CurrentCultureIgnoreCase));

            //PATCH: changes the layout to allow a better display if more than 10 subs
            //the table scales around its center, so more columns plus a smaller scale keep every row on screen
            var gridLayoutGroup = __instance.subclassesTable.GetComponent<GridLayoutGroup>();
            var rectTransform = __instance.subclassesTable.GetComponent<RectTransform>();
            var count = subclasses.Count;
            int columns;
            float scale;

            if (count > 30)
            {
                columns = 8;
                scale = 0.6f;
            }
            else if (count > 10)
            {
                columns = 6;
                scale = 0.8f;
            }
            else
            {
                columns = 5;
                scale = 1f;
            }

            gridLayoutGroup.constraintCount = columns;
            rectTransform.localScale = new Vector3(scale, scale, scale);

            //localScale doesn't change the layout size, which left a big gap and made the modal taller than the screen
            //so pin the table top and report the scaled height to the parent layout
            var rows = Mathf.CeilToInt(count / (float)columns);
            var height = gridLayoutGroup.padding.vertical +
                         (rows * gridLayoutGroup.cellSize.y) +
                         (Mathf.Max(0, rows - 1) * gridLayoutGroup.spacing.y);

            rectTransform.pivot = new Vector2(rectTransform.pivot.x, 1f);

            if (!__instance.subclassesTable.TryGetComponent<LayoutElement>(out var layoutElement))
            {
                layoutElement = __instance.subclassesTable.gameObject.AddComponent<LayoutElement>();
            }

            layoutElement.layoutPriority = 2;
            layoutElement.minHeight = height * scale;
            layoutElement.preferredHeight = height * scale;
        }
    }
}
