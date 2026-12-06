using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using HarmonyLib;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;

namespace SolastaUnfinishedBusiness.Patches;

[UsedImplicitly]
public static class CharacterStageRaceSelectionPanelPatcher
{
    [HarmonyPatch(typeof(CharacterStageRaceSelectionPanel), nameof(CharacterStageRaceSelectionPanel.OnBeginShow))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class OnBeginShow_Patch
    {
        [UsedImplicitly]
        public static void Prefix([NotNull] CharacterStageRaceSelectionPanel __instance)
        {
            //PATCH: avoids a restart when enabling / disabling races on the Mod UI panel
            var allRaces = new List<CharacterRaceDefinition>();
            var subRaces = new List<CharacterRaceDefinition>();

            allRaces.AddRange(DatabaseRepository.GetDatabase<CharacterRaceDefinition>()
                .Where(x => !x.GuiPresentation.Hidden));

            __instance.eligibleRaces.Clear();
            __instance.sortedSubRaces.Clear();
            __instance.selectedSubRace.Clear();

            foreach (var characterRaceDefinition in allRaces
                         .Where(x => x.SubRaces is { Count: > 0 }))
            {
                if (characterRaceDefinition.SubRaces.Count > __instance.maxSubRacesPerRace)
                {
                    __instance.maxSubRacesPerRace = characterRaceDefinition.SubRaces.Count;
                }

                foreach (var subRace in characterRaceDefinition.SubRaces)
                {
                    subRaces.TryAdd(subRace);
                }
            }

            var num = 0;

            foreach (var key in allRaces
                         .Where(x => !subRaces.Contains(x)))
            {
                __instance.eligibleRaces.Add(key);
                __instance.selectedSubRace.Add(num++, 0);
                __instance.sortedSubRaces.Add(key, []);

                if (key.SubRaces.Count == 0)
                {
                    continue;
                }

                foreach (var subRace in key.SubRaces
                             .Where(x => !x.GuiPresentation.Hidden))
                {
                    __instance.sortedSubRaces[key].Add(subRace);
                }

                __instance.sortedSubRaces[key].Sort(__instance);
            }

            var visibleRaces = DatabaseRepository.GetDatabase<CharacterRaceDefinition>()
                .Where(x => !x.GuiPresentation.Hidden);
            var characterRaceDefinitions = visibleRaces as CharacterRaceDefinition[] ?? visibleRaces.ToArray();
            var visibleSubRaces = characterRaceDefinitions.SelectMany(x => x.SubRaces);
            var visibleMainRaces = characterRaceDefinitions.Where(x => !visibleSubRaces.Contains(x));
            var raceDefinitions = visibleMainRaces as CharacterRaceDefinition[] ?? visibleMainRaces.ToArray();

            __instance.eligibleRaces.SetRange(raceDefinitions.OrderBy(x => x.FormatTitle()));
            __instance.selectedSubRace.Clear();

            for (var key = 0; key < raceDefinitions.Length; ++key)
            {
                __instance.selectedSubRace[key] = 0;
            }
        }
    }

    [HarmonyPatch(typeof(CharacterStageRaceSelectionPanel), nameof(CharacterStageRaceSelectionPanel.RefreshCharacter))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class RefreshCharacter_Patch
    {
        [UsedImplicitly]
        public static void Prefix(
            [NotNull] CharacterStageRaceSelectionPanel __instance,
            ref string selectedFaceAndSkinColor)
        {
            //PATCH: a refresh that only carries a skin color (control scheme change, feature choice) never assigns the
            //race, so after picking another race the hero kept the previous race and its random model. If the hero's
            //race doesn't match the selection, force a full assign
            if (string.IsNullOrEmpty(selectedFaceAndSkinColor) ||
                __instance.selectedRace < 0 ||
                __instance.selectedRace >= __instance.eligibleRaces.Count)
            {
                return;
            }

            var hero = __instance.currentHero;
            var race = __instance.eligibleRaces[__instance.selectedRace];
            var subRaces = __instance.sortedSubRaces[race];
            var subRace = subRaces.Count > 0 ? subRaces[__instance.selectedSubRace[__instance.selectedRace]] : null;

            if (hero.RaceDefinition != race || hero.SubRaceDefinition != subRace)
            {
                selectedFaceAndSkinColor = string.Empty;
            }
        }
    }
}
