using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.CustomUI;

namespace SolastaUnfinishedBusiness.Feats;

// The feats that count as 2024 feats: the ones in the 2024 Player's Handbook, Dungeon Master's Guide, Arcana
// Unleashed, Ravenloft: The Horrors Within, Forge of the Artificer and Heroes of Faerun. Every feat built as a
// 2024 feat registers itself here with Add. The existing feats below already match the 2024 text.
//
// When the FeatsOnly2024 setting is on, the feat panel hides every feat that is not in this set. The saved
// FeatEnabled settings are never touched, so turning the setting off brings everything back.
internal static class Feats2024Set
{
    // existing feats and groups whose text already matches the 2024 version (or is close enough)
    private static readonly string[] ExistingNames =
    [
        // PHB Origin
        "FeatSavageAttack", "FeatTough", "FeatTavernBrawler", "FeatGroupMagicInitiate",
        // PHB General
        "FeatGroupChef", "FeatGroupColdCaster", "FeatGroupFairyTrickster", "FeatGroupFeyTouched",
        "FeatGroupMediumArmor", "FeatGroupPiercer", "FeatGroupElementalAdept", "FeatGroupSkillExpert", "FeatGroupSlasher", "FeatGroupSpellSniper",
        "FeatGroupTelekinetic", "FeatGroupWarCaster", "FeatGroupWeaponMastery", "FeatSkulker",
        // PHB General, fork 2024 versions
        "FeatCrossbowExpert2024", "FeatDefensiveDuelist2024", "FeatGreatWeaponMaster2024",
        "FeatGroupCrusher2024", "FeatGroupDualWielder2024", "FeatGroupMediumArmorMaster2024", "FeatGroupGrappler2024", "FeatGroupMageSlayer2024",
        "FeatGroupPolearmMaster2024", "FeatGroupSentinel2024", "FeatSharpshooter2024", "FeatShieldMaster2024",
        // PHB Fighting Style feats
        "FeatGroupFightingStyle",
        // Ravenloft: The Horrors Within
        "FeatSurvivor",
        // Arcana Unleashed
        "FeatArcaneInfiltrator", "FeatTransmutedAnatomy", "FeatGroupAbjurationAdept", "FeatGroupArcaneEloquence",
        "FeatGroupArcaneOmens", "FeatGroupConjurationAdept", "FeatGroupEvocationAdept",
        "FeatGroupMagicConnoisseur", "FeatGroupNecromancyAdept", "FeatGroupPortalJumper", "FeatGroupRuneShaper",
        "FeatGroupSpellResistant", "FeatGroupSpellSubterfuge"
    ];

    // sub feats of an allowed group that are not 2024 feats
    private static readonly string[] ExcludedNames =
    [
        "FeatMagicInitiateBard", "FeatMagicInitiateSorcerer", "FeatMagicInitiateWarlock"
    ];

    // fighting styles that exist as 2024 Fighting Style feats
    private static readonly string[] FightingStyleNames =
    [
        "Archery", "Defense", "Dueling", "GreatWeapon", "Protection", "TwoWeapon", "BlindFighting",
        "Interception"
    ];

    private static readonly List<FeatDefinition> Added = [];
    private static HashSet<FeatDefinition> _allowed;

    // registers a feat or feat group built as a 2024 feat
    internal static T Add<T>(T featDefinition) where T : FeatDefinition
    {
        Added.Add(featDefinition);
        _allowed = null;

        return featDefinition;
    }

    private static HashSet<FeatDefinition> Allowed => _allowed ??= BuildAllowed();

    private static HashSet<FeatDefinition> BuildAllowed()
    {
        var db = DatabaseRepository.GetDatabase<FeatDefinition>();
        var allowed = new HashSet<FeatDefinition>(Added);

        foreach (var name in ExistingNames)
        {
            if (db.TryGetElement(name, out var featDefinition))
            {
                allowed.Add(featDefinition);
            }
        }

        // sub feats of every allowed group are allowed as well
        var pending = new Stack<FeatDefinition>(allowed);

        while (pending.Count > 0)
        {
            var current = pending.Pop();
            var group = current.GetFirstSubFeatureOfType<IGroupedFeat>();

            // fighting style feats are picked one by one below
            if (group == null || current.Name == "FeatGroupFightingStyle")
            {
                continue;
            }

            foreach (var subFeat in group.GetSubFeats(true).Where(x => !ExcludedNames.Contains(x.Name)))
            {
                if (allowed.Add(subFeat))
                {
                    pending.Push(subFeat);
                }
            }
        }

        // the fighting style feats are individual feats named Feat<StyleName>
        foreach (var style in FightingStyleNames)
        {
            if (db.TryGetElement($"Feat{style}", out var styleFeat))
            {
                allowed.Add(styleFeat);
            }
        }

        return allowed;
    }

    internal static bool IsHiddenBy2024Mode(FeatDefinition featDefinition)
    {
        return Main.Settings.FeatsOnly2024 && !Allowed.Contains(featDefinition);
    }
}
