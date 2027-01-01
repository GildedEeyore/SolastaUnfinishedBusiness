using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.CustomUI;
using SolastaUnfinishedBusiness.Feats;
using SolastaUnfinishedBusiness.Models;
using static RuleDefinitions;

namespace SolastaUnfinishedBusiness.Backgrounds;

// 2024 (tabletop) backgrounds. Every definition name starts with Prefix so other code can tell them apart.
internal static class Backgrounds2024
{
    internal const string Prefix = "Background2024";

    private sealed record Row(
        string Key,
        string Title,
        string[] Abilities,
        string[] Skills,
        string ToolType,
        string FeatDisplay,
        string[] FeatChoices,
        string Equipment,
        string SpriteFrom,
        string[] Flags,
        string StaticSpeech,
        string Speech);

    private static readonly Row[] Rows =
    [
        new("Acolyte", "Acolyte", ["Intelligence","Wisdom","Charisma"], ["Insight","Religion"], "ScrollKitType", "Magic Initiate (Cleric)", ["FeatMagicInitiateCleric"], "g:8;p:CraftingStarterPack;t:ScrollKit;f:HolySymbolAmulet;x:ClothesCommon", "Acolyte", ["Lawfulness","Helpfulness","Self-Preservation","Friendliness"], "Formal", "Formal"),
        new("Charlatan", "Charlatan", ["Dexterity","Constitution","Charisma"], ["Deception","SleightOfHand"], "ThievesToolsType", "Skilled", ["SKILLED"], "g:15;p:DiplomatPack|g:15;t:ThievesTool;r:ClothesNoble", "Spy", ["Greed","Selfishness","Cynicism","Pragmatism"], "Slang", "Slang"),
        new("Criminal", "Criminal", ["Dexterity","Constitution","Intelligence"], ["SleightOfHand","Stealth"], "ThievesToolsType", "Alert", ["FeatAlert2024"], "g:16;w:Dagger*2;p:BurglarPack;t:ThievesTool;x:ClothesCommon", "Lowlife", ["Greed","Self-Preservation","Cynicism","Violence"], "Slang", "Slang"),
        new("Farmer", "Farmer", ["Strength","Constitution","Wisdom"], ["AnimalHandling","Nature"], "HerbalismKitType", "Tough", ["FeatTough"], "g:30;w:Dagger;t:HerbalismKit;r:ClothesCommon", "Wanderer", ["Pragmatism","Helpfulness","Self-Preservation","Friendliness"], "Slang", "Slang"),
        new("Guard", "Guard", ["Strength","Intelligence","Wisdom"], ["Athletics","Perception"], null, "Alert", ["FeatAlert2024"], "g:12;w:LightCrossbow;a:Bolt;x:Spear;x:ClothesCommon", "Lawkeeper", ["Authority","Lawfulness","Pragmatism","Violence"], "Normal", "Casual"),
        new("Guide", "Guide", ["Dexterity","Constitution","Wisdom"], ["Stealth","Survival"], "HerbalismKitType", "Magic Initiate (Druid)", ["FeatMagicInitiateDruid"], "g:3;w:Shortbow;a:Arrow;p:ExplorerPack;x:HerbalismKit;x:ClothesCommon", "Wanderer", ["Self-Preservation","Pragmatism","Friendliness","Selfishness"], "Slang", "Slang"),
        new("Hermit", "Hermit", ["Constitution","Wisdom","Charisma"], ["Medecine","Religion"], "HerbalismKitType", "Healer", ["FeatHealer2024"], "g:16;w:Quarterstaff;p:CraftingStarterPack;t:HerbalismKit;x:ClothesCommon", "Aescetic_Background", ["Self-Preservation","Cynicism","Selfishness","Helpfulness"], "Normal", "Casual"),
        new("Merchant", "Merchant", ["Constitution","Intelligence","Charisma"], ["AnimalHandling","Persuasion"], null, "Lucky", ["FeatLucky2024"], "g:22;p:ExplorerPack;r:ClothesCommon", "Aristocrat", ["Greed","Pragmatism","Self-Preservation","Friendliness"], "Normal", "Casual"),
        new("Noble", "Noble", ["Strength","Intelligence","Charisma"], ["History","Persuasion"], null, "Skilled", ["SKILLED"], "g:29;r:ClothesNoble", "Aristocrat", ["Authority","Selfishness","Lawfulness","Helpfulness"], "Formal", "Formal"),
        new("Sage", "Sage", ["Constitution","Intelligence","Wisdom"], ["Arcana","History"], "ScrollKitType", "Magic Initiate (Wizard)", ["FeatMagicInitiateWizard"], "g:8;w:Quarterstaff;p:ScholarPack;t:ScrollKit;x:Background_Academic_Notebook;x:ClothesCommon", "Philosopher", ["Pragmatism","Selfishness","Lawfulness","Cynicism"], "Formal", "Formal"),
        new("Sailor", "Sailor", ["Strength","Dexterity","Wisdom"], ["Acrobatics","Perception"], null, "Tavern Brawler", ["FeatTavernBrawler"], "g:20;w:Dagger;p:ExplorerPack;r:ClothesCommon", "Wanderer", ["Pragmatism","Violence","Greed","Friendliness"], "Slang", "Slang"),
        new("Scribe", "Scribe", ["Dexterity","Intelligence","Wisdom"], ["Investigation","Perception"], "ScrollKitType", "Skilled", ["SKILLED"], "g:23;t:ScrollKit;i:Background_Academic_Notebook;r:ClothesNoble", "Academic", ["Lawfulness","Pragmatism","Self-Preservation","Greed"], "Formal", "Formal"),
        new("Soldier", "Soldier", ["Strength","Dexterity","Constitution"], ["Athletics","Intimidation"], "ArtisanToolSmithToolsType", "Savage Attacker", ["FeatSavageAttack"], "g:14;w:Shortbow;a:Arrow;p:DungeoneerPack;x:Spear;x:ClothesCommon", "SellSword", ["Authority","Violence","Lawfulness","Pragmatism"], "Slang", "Slang"),
        new("Wayfarer", "Wayfarer", ["Dexterity","Wisdom","Charisma"], ["Insight","Stealth"], "ThievesToolsType", "Lucky", ["FeatLucky2024"], "g:16;w:Dagger*2;p:ExplorerPack;t:ThievesTool;x:ClothesCommon", "Wanderer", ["Self-Preservation","Greed","Friendliness","Pragmatism"], "Slang", "Slang"),
        new("ChondathanFreebooter", "Chondathan Freebooter", ["Strength","Dexterity","Wisdom"], ["Athletics","SleightOfHand"], "ThievesToolsType", "Skilled", ["SKILLED"], "g:38;w:Dagger;p:ExplorerPack;r:ClothesCommon", "SellSword", ["Greed","Pragmatism","Violence","Selfishness"], "Slang", "Slang"),
        new("DeadMagicDweller", "Dead Magic Dweller", ["Strength","Constitution","Wisdom"], ["Medecine","Survival"], "HerbalismKitType", "Healer", ["FeatHealer2024"], "g:32;w:Quarterstaff;p:ExplorerPack;r:ClothesCommon", "Occultist_Background", ["Self-Preservation","Pragmatism","Cynicism","Selfishness"], "Slang", "Slang"),
        new("FlamingFistMercenary", "Flaming Fist Mercenary", ["Strength","Constitution","Charisma"], ["Intimidation","Perception"], "ArtisanToolSmithToolsType", "Tough", ["FeatTough"], "g:4;w:Mace;t:ArtisanToolSmithTools;r:ClothesNoble", "SellSword", ["Authority","Violence","Greed","Pragmatism"], "Slang", "Slang"),
        new("GenieTouched", "Genie Touched", ["Dexterity","Wisdom","Charisma"], ["Perception","Persuasion"], "EnchantingToolType", "Magic Initiate (Wizard)", ["FeatMagicInitiateWizard"], "g:2;r:ClothesNoble", "Occultist_Background", ["Selfishness","Greed","Friendliness","Self-Preservation"], "Formal", "Formal"),
        new("IceFisher", "Ice Fisher", ["Strength","Dexterity","Constitution"], ["AnimalHandling","Athletics"], null, "Alert", ["FeatAlert2024"], "g:35;w:Handaxe;p:ExplorerPack;r:ClothesCommon", "Wanderer", ["Pragmatism","Self-Preservation","Friendliness","Selfishness"], "Slang", "Slang"),
        new("MoonwellPilgrim", "Moonwell Pilgrim", ["Constitution","Wisdom","Charisma"], ["Nature","Performance"], "HerbalismKitType", "Magic Initiate (Druid)", ["FeatMagicInitiateDruid"], "g:13;w:Quarterstaff;p:ExplorerPack;t:HerbalismKit;x:ClothesCommon", "Aescetic_Background", ["Helpfulness","Friendliness","Self-Preservation","Lawfulness"], "Normal", "Casual"),
        new("MulhorandiTombRaider", "Mulhorandi Tomb Raider", ["Dexterity","Constitution","Intelligence"], ["Investigation","Religion"], "ThievesToolsType", "Lucky", ["FeatLucky2024"], "g:26;w:Dagger;p:DungeoneerPack;t:ThievesTool;x:Club;x:ClothesCommon", "Lowlife", ["Greed","Self-Preservation","Pragmatism","Selfishness"], "Normal", "Casual"),
        new("RashemiWanderer", "Rashemi Wanderer", ["Strength","Constitution","Charisma"], ["Intimidation","Perception"], "HerbalismKitType", "Tough", ["FeatTough"], "g:23;p:ExplorerPack;r:ClothesCommon", "Wanderer", ["Self-Preservation","Selfishness","Pragmatism","Violence"], "Slang", "Slang"),
        new("ShadowmastersExile", "Shadowmaster's Exile", ["Dexterity","Intelligence","Charisma"], ["Acrobatics","Stealth"], "ThievesToolsType", "Savage Attacker", ["FeatSavageAttack"], "g:3;w:Dagger*2;p:BurglarPack;t:ThievesTool;x:ClothesCommon", "Spy", ["Self-Preservation","Cynicism","Greed","Violence"], "Slang", "Slang"),
        new("AgentOfTheNinthQuill", "Agent of the Ninth Quill", ["Dexterity","Intelligence","Charisma"], ["Arcana","SleightOfHand"], "ThievesToolsType", "Arcane Infiltrator", ["FeatArcaneInfiltrator"], "g:10;w:Dagger*2;p:BurglarPack;t:ThievesTool;x:ClothesNoble", "Spy", ["Self-Preservation","Cynicism","Pragmatism","Greed"], "Normal", "Casual"),
        new("BejeweledConclaveSpy", "Bejeweled Conclave Spy", ["Dexterity","Wisdom","Charisma"], ["Deception","Perception"], "PoisonersKitType", "Arcane Eloquence", ["FeatGroupArcaneEloquence","FeatArcaneEloquenceCha","FeatArcaneEloquenceInt","FeatArcaneEloquenceWis"], "g:12;w:Dagger;t:PoisonersKit;r:ClothesNoble", "Spy", ["Self-Preservation","Cynicism","Greed","Selfishness"], "Formal", "Formal"),
        new("CosmicDawnExperiment", "Cosmic Dawn Experiment", ["Strength","Dexterity","Constitution"], ["Athletics","Survival"], "EnchantingToolType", "Transmuted Anatomy", ["FeatTransmutedAnatomy"], "g:25;w:Quarterstaff;p:ExplorerPack;r:ClothesCommon", "Occultist_Background", ["Cynicism","Selfishness","Self-Preservation","Violence"], "Normal", "Casual"),
        new("HorizonWeaverInitiate", "Horizon Weaver Initiate", ["Dexterity","Constitution","Wisdom"], ["Acrobatics","Survival"], "EnchantingToolType", "Portal Jumper", ["FeatGroupPortalJumper","FeatPortalJumperNecrotic","FeatPortalJumperPsychic","FeatPortalJumperRadiant"], "g:24;w:Dagger;p:ExplorerPack;r:ClothesCommon", "Wanderer", ["Self-Preservation","Pragmatism","Selfishness","Friendliness"], "Normal", "Casual"),
        new("SeerApprentice", "Seer Apprentice", ["Intelligence","Wisdom","Charisma"], ["History","Insight"], "ScrollKitType", "Arcane Omens", ["FeatGroupArcaneOmens","FeatArcaneOmensCha","FeatArcaneOmensInt","FeatArcaneOmensWis"], "g:15;w:Quarterstaff;p:ScholarPack;f:ArcaneFocusOrb;x:ClothesCommon", "Philosopher", ["Self-Preservation","Lawfulness","Helpfulness","Cynicism"], "Formal", "Formal"),
    ];

    private static FeatureDefinitionPointPool _skilledPool;

    // feats a 2024 background grants, so the Human Versatile pool can leave them out
    internal static bool IsBackgroundFeat(CharacterBackgroundDefinition background, FeatDefinition feat)
    {
        if (!background || !feat || !background.Name.StartsWith(Prefix))
        {
            return false;
        }

        var row = Rows.FirstOrDefault(x => Prefix + x.Key == background.Name);

        return row != null && row.FeatChoices.Contains(feat.Name);
    }

    internal static IEnumerable<CharacterBackgroundDefinition> Build()
    {
        return Rows.Select(BuildRow).ToList();
    }

    private static T Db<T>(string name) where T : BaseDefinition
    {
        return DatabaseRepository.GetDatabase<T>().GetElement(name);
    }

    private static FeatureDefinition BuildFeatPool(Row row, string name)
    {
        if (row.FeatChoices[0] == "SKILLED")
        {
            // Skilled does not work as a feat in game, so give its three skills directly
            return _skilledPool ??= FeatureDefinitionPointPoolBuilder
                .Create("PointPoolBackground2024Skilled")
                .SetGuiPresentation("Feature/&PointPoolSkilledTitle", "Feature/&PointPoolSkilledDescription")
                .SetPool(HeroDefinitions.PointsPoolType.Skill, 3)
                .AddToDB();
        }

        var choices = row.FeatChoices.ToList();

        if (choices[0] == "ORIGIN")
        {
            // feat is not in the mod yet: let the player pick any Origin feat instead
            choices =
            [
                GroupFeats.FeatGroupOrigin.Name, "FeatAlert2024", "FeatTough", "FeatLucky2024", "FeatHealer2024",
                "FeatSavageAttack", "FeatTavernBrawler", "FeatSurvivor", "FeatArcaneInfiltrator",
                "FeatMagicInitiateBard", "FeatMagicInitiateCleric", "FeatMagicInitiateDruid",
                "FeatMagicInitiateSorcerer", "FeatMagicInitiateWarlock", "FeatMagicInitiateWizard",
                .. ArcanaUnleashedFeats.OriginFeatChoices
            ];
        }

        // grouped feats only show their group button in the feat panel, so the pool must also allow every
        // group that holds a choice, or the panel greys everything out and Auto has nothing to pick
        AddContainingGroups(choices);

        return FeatureDefinitionPointPoolBuilder
            .Create($"PointPool{name}Feat")
            .SetGuiPresentation(
                Gui.Format("Feature/&BackgroundBonusFeatTitle"),
                Gui.Format("Feature/&BackgroundBonusFeatDescription", row.FeatDisplay))
            .SetPool(HeroDefinitions.PointsPoolType.Feat, 1)
            .RestrictChoices([.. choices.Distinct()])
            .AddToDB();
    }

    private static void AddContainingGroups(List<string> choices)
    {
        bool added;

        do
        {
            added = false;

            foreach (var group in GroupFeats.Groups.Where(g => !choices.Contains(g.Name)))
            {
                var subFeats = group.GetFirstSubFeatureOfType<IGroupedFeat>()?.GetSubFeats(true) ?? [];

                if (!subFeats.Any(f => choices.Contains(f.Name)))
                {
                    continue;
                }

                choices.Add(group.Name);
                added = true;
            }
        } while (added);
    }

    private static readonly Dictionary<int, ItemDefinition> GoldPiles = [];

    // one wealth pile per amount so the equipment list shows a single line such as "13 gp"
    private static ItemDefinition GoldPile(int gold)
    {
        if (GoldPiles.TryGetValue(gold, out var pile))
        {
            return pile;
        }

        pile = ItemDefinitionBuilder
            .Create(Db<ItemDefinition>("StartingWealth_10GP"), $"{Prefix}StartingWealth{gold}GP")
            .AddToDB();
        pile.wealthPileDefinition.wealth[1] = gold;
        GoldPiles.Add(gold, pile);

        return pile;
    }

    private static readonly Dictionary<string, FeatureDefinitionProficiency> ToolProficiencies = [];

    // one shared tool feature per tool type, titled with the tool's own name
    private static FeatureDefinitionProficiency ToolProficiency(string toolType)
    {
        if (!ToolProficiencies.TryGetValue(toolType, out var feature))
        {
            feature = FeatureDefinitionProficiencyBuilder
                .Create($"Proficiency{Prefix}Tool{toolType}")
                .SetGuiPresentation(Category.Feature)
                .SetProficiencies(ProficiencyType.Tool, toolType)
                .AddToDB();
            ToolProficiencies.Add(toolType, feature);
        }

        return feature;
    }

    // items that do not fit the four-line equipment panel are put inside the background's starter pack, so
    // the character still receives them but the panel does not list them
    private static ItemDefinition BuildKit(string name, ItemDefinition pack, List<string> extras, bool replaceContents)
    {
        var kit = ItemDefinitionBuilder.Create(pack, name).AddToDB();
        var occurrences = kit.StarterPackDescription.ItemOccurencesList;

        if (replaceContents)
        {
            occurrences.Clear();
            kit.GuiPresentation.Title = "Equipment/&Background2024KitTitle";
            kit.GuiPresentation.Description = "Equipment/&Background2024KitDescription";
        }

        foreach (var extra in extras)
        {
            occurrences.Add(new ItemOccurence
            {
                itemMode = ItemOccurence.SelectionMode.Explicit,
                itemDefinition = Db<ItemDefinition>(extra),
                diceNumber = 1,
                diceType = DieType.D1,
                additiveModifier = 0
            });
        }

        return kit;
    }

    private static void AddEquipment(CharacterBackgroundDefinitionBuilder builder, string name, string equipment)
    {
        var columns = new List<List<CharacterClassDefinition.HeroEquipmentOption>>();

        foreach (var column in equipment.Split('|'))
        {
            var options = new List<CharacterClassDefinition.HeroEquipmentOption>();
            ItemDefinition packOverride = null;
            var extras = column.Split(';').Where(x => x[0] == 'x').Select(x => x.Substring(2)).ToList();
            var packName = column.Split(';').Where(x => x[0] == 'p').Select(x => x.Substring(2)).FirstOrDefault();

            if (extras.Count > 0)
            {
                // a background without a pack (Guard) gets an emptied Explorer's Pack titled "Starting Gear"
                var kit = BuildKit($"{name}Kit", Db<ItemDefinition>(packName ?? "ExplorerPack"), extras,
                    packName == null);

                if (packName == null)
                {
                    options.Add(EquipmentOptionsBuilder.Option(kit, EquipmentDefinitions.OptionGenericItem, 1));
                }
                else
                {
                    packOverride = kit;
                }
            }

            foreach (var entry in column.Split(';'))
            {
                var kind = entry[0];
                var value = entry.Substring(2);

                if (kind == 'x')
                {
                    continue;
                }

                switch (kind)
                {
                    case 'g':
                        options.Add(EquipmentOptionsBuilder.Option(
                            GoldPile(int.Parse(value)), "WealthPile", 1));

                        break;
                    case 'w':
                        var parts = value.Split('*');
                        options.Add(EquipmentOptionsBuilder.Option(Db<ItemDefinition>(parts[0]),
                            EquipmentDefinitions.OptionWeapon, parts.Length > 1 ? int.Parse(parts[1]) : 1));
                        break;
                    case 'a':
                        options.Add(EquipmentOptionsBuilder.Option(Db<ItemDefinition>(value),
                            EquipmentDefinitions.OptionAmmoPack, 1));
                        break;
                    case 'p':
                    case 'i':
                        options.Add(EquipmentOptionsBuilder.Option(
                            kind == 'p' && packOverride != null ? packOverride : Db<ItemDefinition>(value),
                            EquipmentDefinitions.OptionGenericItem, 1));
                        break;
                    case 't':
                        options.Add(EquipmentOptionsBuilder.Option(Db<ItemDefinition>(value), "Tool", 1));
                        break;
                    case 'r':
                        options.Add(EquipmentOptionsBuilder.Option(Db<ItemDefinition>(value),
                            EquipmentDefinitions.OptionArmor, 1));
                        break;
                    case 'f':
                        options.Add(EquipmentOptionsBuilder.Option(Db<ItemDefinition>(value),
                            EquipmentDefinitions.OptionFocus, 1));
                        break;
                }
            }

            columns.Add(options);
        }

        builder.AddEquipmentRow([.. columns]);
    }

    private static CharacterBackgroundDefinition BuildRow(Row row)
    {
        var name = Prefix + row.Key;
        var sprite = Db<CharacterBackgroundDefinition>(row.SpriteFrom);

        var features = new List<FeatureDefinition>
        {
            Tabletop2024Context.BackgroundASIHelper.BuildBackgroundASI(
                name, row.Abilities[0], row.Abilities[1], row.Abilities[2]),
            FeatureDefinitionProficiencyBuilder
                .Create($"Proficiency{name}Skills")
                .SetGuiPresentation(Category.Feature)
                .SetProficiencies(ProficiencyType.Skill, row.Skills)
                .AddToDB()
        };

        if (row.ToolType != null)
        {
            features.Add(ToolProficiency(row.ToolType));
        }

        features.Add(BuildFeatPool(row, name));

        var builder = CharacterBackgroundDefinitionBuilder
            .Create(name)
            .SetGuiPresentation(Category.Background, sprite)
            .SetBanterList(row.Speech switch
            {
                "Formal" => BanterDefinitions.BanterList.Formal,
                "Slang" => BanterDefinitions.BanterList.Serious,
                _ => BanterDefinitions.BanterList.Heroic
            })
            .SetFeatures([.. features]);

        // choose 2 of the 4 personality flags
        builder.AddDefaultOptionalPersonality(row.Flags[0]);
        builder.AddDefaultOptionalPersonality(row.Flags[1]);

        foreach (var flag in row.Flags)
        {
            builder.AddOptionalPersonality(flag, 8);
        }

        builder.AddStaticPersonality(row.StaticSpeech, 30);

        if (row.StaticSpeech != "Normal")
        {
            builder.AddStaticPersonality("Normal", 5);
        }

        AddEquipment(builder, name, row.Equipment);

        return builder.AddToDB();
    }
}
