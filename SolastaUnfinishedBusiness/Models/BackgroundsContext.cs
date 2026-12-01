using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Backgrounds;

namespace SolastaUnfinishedBusiness.Models;

internal static class BackgroundsContext
{
    internal static HashSet<CharacterBackgroundDefinition> Backgrounds { get; private set; } = [];

    internal static void Load()
    {
        LoadBackground(BackgroundsBuilders.BuildBackgroundDevoted());
        LoadBackground(BackgroundsBuilders.BuildBackgroundFarmer());
        LoadBackground(BackgroundsBuilders.BuildBackgroundMilitia());
        LoadBackground(BackgroundsBuilders.BuildBackgroundTroublemaker());

        SortAndPare();
    }

    // 2024 backgrounds rely on feats and the background ASI helper, so they load late
    internal static void LateLoad()
    {
        foreach (var background in Backgrounds2024.Build())
        {
            LoadBackground(background);
        }

        SortAndPare();
        SwitchTabletop();
    }

    private static void SortAndPare()
    {
        // sorting
        Backgrounds = [.. Backgrounds.OrderBy(x => x.FormatTitle())];

        // settings paring (only once the 2024 backgrounds exist, otherwise their entries would be dropped)
        if (!Backgrounds.Any(x => x.Name.StartsWith(Backgrounds2024.Prefix)) && !_lateLoaded)
        {
            return;
        }

        foreach (var name in Main.Settings.BackgroundEnabled
                     .Where(name => Backgrounds.All(x => x.Name != name))
                     .ToArray())
        {
            Main.Settings.BackgroundEnabled.Remove(name);
        }
    }

    private static bool _lateLoaded;
    private static readonly Dictionary<CharacterBackgroundDefinition, bool> OriginalHidden = [];

    internal static bool Is2024Background(BaseDefinition definition)
    {
        return definition.Name.StartsWith(Backgrounds2024.Prefix);
    }

    // Tabletop mode: only the 2024 backgrounds are visible, every other background (base game or mod) is hidden
    internal static void SwitchTabletop()
    {
        _lateLoaded = true;

        var all = DatabaseRepository.GetDatabase<CharacterBackgroundDefinition>();

        foreach (var background in all)
        {
            OriginalHidden.TryAdd(background, background.GuiPresentation.hidden);
        }

        if (Main.Settings.EnableTabletopBackgrounds)
        {
            if (Main.Settings.BackgroundEnabledBeforeTabletop.Count == 0)
            {
                Main.Settings.BackgroundEnabledBeforeTabletop.AddRange(
                    Main.Settings.BackgroundEnabled.Where(x => !x.StartsWith(Backgrounds2024.Prefix)));
            }

            Main.Settings.BackgroundEnabled.Clear();
            Main.Settings.BackgroundEnabled.AddRange(Backgrounds.Where(Is2024Background).Select(x => x.Name));

            foreach (var background in all)
            {
                background.GuiPresentation.hidden = !Is2024Background(background);
            }

            return;
        }

        // back to normal: restore previous selection and original visibility
        Main.Settings.BackgroundEnabled.RemoveAll(x => x.StartsWith(Backgrounds2024.Prefix));

        foreach (var name in Main.Settings.BackgroundEnabledBeforeTabletop.Where(
                     name => Backgrounds.Any(x => x.Name == name)))
        {
            Main.Settings.BackgroundEnabled.TryAdd(name);
        }

        Main.Settings.BackgroundEnabledBeforeTabletop.Clear();

        foreach (var background in all)
        {
            if (Is2024Background(background))
            {
                background.GuiPresentation.hidden = true;
            }
            else if (Backgrounds.Contains(background))
            {
                UpdateBackgroundVisibility(background);
            }
            else if (OriginalHidden.TryGetValue(background, out var hidden))
            {
                background.GuiPresentation.hidden = hidden;
            }
        }
    }

    [UsedImplicitly]
    internal static void LoadBackground([NotNull] CharacterBackgroundDefinition characterBackgroundDefinition)
    {
        Backgrounds.Add(characterBackgroundDefinition);
        UpdateBackgroundVisibility(characterBackgroundDefinition);
    }

    private static void UpdateBackgroundVisibility([NotNull] BaseDefinition characterBackgroundDefinition)
    {
        characterBackgroundDefinition.GuiPresentation.hidden =
            !Main.Settings.BackgroundEnabled.Contains(characterBackgroundDefinition.Name);
    }

    internal static void Switch(CharacterBackgroundDefinition characterBackgroundDefinition, bool active)
    {
        if (!Backgrounds.Contains(characterBackgroundDefinition))
        {
            return;
        }

        var name = characterBackgroundDefinition.Name;

        // in tabletop mode only the 2024 backgrounds are available
        if (Main.Settings.EnableTabletopBackgrounds && !Is2024Background(characterBackgroundDefinition))
        {
            return;
        }

        if (active)
        {
            Main.Settings.BackgroundEnabled.TryAdd(name);
        }
        else
        {
            Main.Settings.BackgroundEnabled.Remove(name);
        }

        UpdateBackgroundVisibility(characterBackgroundDefinition);
    }
}
