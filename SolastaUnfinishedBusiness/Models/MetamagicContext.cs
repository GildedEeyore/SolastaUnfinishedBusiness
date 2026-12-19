using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api;
using static SolastaUnfinishedBusiness.Subclasses.Builders.MetamagicBuilders;

namespace SolastaUnfinishedBusiness.Models;

internal static class MetamagicContext
{
    internal static HashSet<MetamagicOptionDefinition> Metamagic { get; private set; } = [];

    // the ten 2024 options: the vanilla ones plus the mod's Seeking and Transmuted
    private static readonly HashSet<string> Metamagic2024Names =
    [
        "MetamagicCarefullSpell", "MetamagicDistantSpell", "MetamagicEmpoweredSpell", "MetamagicExtendedSpell",
        "MetamagicHeightenedSpell", "MetamagicQuickenedSpell", "MetamagicSeekingSpell", "MetamagicSubtleSpell",
        "MetamagicTransmutedSpell", "MetamagicTwinnedSpell"
    ];

    // options that are not offered as a choice, they are granted by a feature
    private static readonly HashSet<string> MetamagicGrantedByFeatures = ["MetamagicEmbodimentOfTheLaw"];

    private sealed record OriginalMetamagic(
        bool Hidden, string Description, RuleDefinitions.MetamagicCostMethod CostMethod, int Cost);

    private static readonly Dictionary<string, OriginalMetamagic> Originals = [];

    private static bool Uses2024Options => Main.Settings.EnableSorcererMetamagicOptions2024;

    // 2024 rules text, cost and visibility of the options
    internal static void Switch2024Metamagic()
    {
        foreach (var option in DatabaseRepository.GetDatabase<MetamagicOptionDefinition>())
        {
            if (MetamagicGrantedByFeatures.Contains(option.Name))
            {
                option.GuiPresentation.hidden = true;
                continue;
            }

            if (!Originals.ContainsKey(option.Name))
            {
                Originals[option.Name] = new OriginalMetamagic(
                    option.GuiPresentation.hidden,
                    option.GuiPresentation.description,
                    option.CostMethod,
                    option.SorceryPointsCost);
            }

            var original = Originals[option.Name];

            if (Uses2024Options)
            {
                option.GuiPresentation.hidden = !Metamagic2024Names.Contains(option.Name);

                if (Metamagic2024Names.Contains(option.Name))
                {
                    option.GuiPresentation.description = $"Feature/&{option.Name}2024Description";

                    switch (option.Name)
                    {
                        case "MetamagicHeightenedSpell":
                            option.costMethod = RuleDefinitions.MetamagicCostMethod.FixedValue;
                            option.sorceryPointsCost = 2;
                            break;
                        case "MetamagicTwinnedSpell":
                            option.costMethod = RuleDefinitions.MetamagicCostMethod.FixedValue;
                            option.sorceryPointsCost = 1;
                            break;
                    }
                }
            }
            else
            {
                option.GuiPresentation.hidden = Metamagic.Contains(option)
                    ? !Main.Settings.MetamagicEnabled.Contains(option.Name)
                    : original.Hidden;
                option.GuiPresentation.description = original.Description;
                option.costMethod = original.CostMethod;
                option.sorceryPointsCost = original.Cost;
            }
        }
    }

    internal static void LateLoad()
    {
        LoadMetamagic(BuildMetamagicAltruisticSpell());
        LoadMetamagic(BuildMetamagicFocusedSpell());
        LoadMetamagic(BuildMetamagicPowerfulSpell());
        LoadMetamagic(BuildMetamagicSeekingSpell());
        LoadMetamagic(BuildMetamagicTransmutedSpell());
        LoadMetamagic(BuildMetamagicWidenedSpell());

        // sorting
        Metamagic = Metamagic.OrderBy(x => x.FormatTitle()).ToHashSet();

        // settings paring
        foreach (var name in Main.Settings.MetamagicEnabled
                     .Where(name => Metamagic.All(x => x.Name != name))
                     .ToArray())
        {
            Main.Settings.MetamagicEnabled.Remove(name);
        }
    }

    private static void LoadMetamagic([NotNull] MetamagicOptionDefinition metamagicDefinition)
    {
        Metamagic.Add(metamagicDefinition);
        UpdateMetamagicVisibility(metamagicDefinition);
    }

    private static void UpdateMetamagicVisibility([NotNull] BaseDefinition metamagicDefinition)
    {
        metamagicDefinition.GuiPresentation.hidden = Uses2024Options
            ? !Metamagic2024Names.Contains(metamagicDefinition.Name)
            : !Main.Settings.MetamagicEnabled.Contains(metamagicDefinition.Name);
    }

    internal static void SwitchMetamagic(MetamagicOptionDefinition metamagicDefinition, bool active)
    {
        if (!Metamagic.Contains(metamagicDefinition))
        {
            return;
        }

        var name = metamagicDefinition.Name;

        if (active)
        {
            Main.Settings.MetamagicEnabled.TryAdd(name);
        }
        else
        {
            Main.Settings.MetamagicEnabled.Remove(name);
        }

        UpdateMetamagicVisibility(metamagicDefinition);
    }

    internal static int CompareMetamagic(MetamagicOptionDefinition a, MetamagicOptionDefinition b)
    {
        var compare = Math.Max(a.SorceryPointsCost, 1) - Math.Max(b.SorceryPointsCost, 1);

        return compare == 0
            ? string.Compare(a.FormatTitle(), b.FormatTitle(), StringComparison.CurrentCultureIgnoreCase)
            : compare;
    }
}
