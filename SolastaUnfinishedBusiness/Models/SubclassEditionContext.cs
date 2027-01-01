using System;
using System.Collections.Generic;
using System.Linq;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Api.LanguageExtensions;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Api;
using SolastaUnfinishedBusiness.Subclasses;
using static FeatureDefinitionAutoPreparedSpells;
using static RuleDefinitions;

namespace SolastaUnfinishedBusiness.Models;

// Subclass edition modes: 2014 only, 2024 only, or 2024 plus the 2014 subclasses that have no 2024 version.
//
// Every subclass falls in one of three groups:
//  - 2024 only: no 2014 counterpart (new in the 2024 rules or already matching the 2024 text)
//  - swappable: one definition whose features are switched between the 2014 and the 2024 text by the mode
//  - 2014: everything else (not updated), hidden in 2024 only mode
internal static partial class SubclassEditionContext
{
    internal const int Mode2014 = 0;
    internal const int Mode2024 = 1;
    internal const int ModeMixed = 2;

    // subclasses that only exist as 2024 (matching the 2024 text, or with no 2014 counterpart)
    private static readonly HashSet<string> Subclasses2024 =
    [
        "CircleOfTheCosmos",
        "CircleOfTheSea",
        "CollegeOfDance",
        "CollegeOfSpirits",
        "CollegeOfGlamour",
        "DomainArcana",
        "DomainGrave",
        "DomainShadow",
        "DomainDiscipline",
        "DomainShadow",
        "DomainWar",
        "InnovationAlchemist",
        "InnovationCartographer",
        "MartialSorrowKnight",
        "OathOfGlory",
        "OathOfTheHoly",
        "OathOfTheNobleGenies",
        "OathOfVengeance",
        "PathOfTheRagingElements",
        "PathOfTheSpiritualGuardian",
        "PathOfTheWorldTree",
        "PathOfTheZealot",
        "PatronGreatOldOne",
        "PatronUndead",
        "PsionMetamorph",
        "PsionPsykinetic",
        "PsionTelepath",
        "RangerBeastMaster",
        "RangerFeyWanderer",
        "RangerHollowWarden",
        "RangerWinterWalker",
        "RoguishAssassin",
        "RoguishPhantom",
        "RoguishScionOfTheThree",
        "RoguishSoulknife",
        "SorcerousAberrantSorcery",
        "SorcerousClockworkSorcery",
        "SorcerousShadowSorcery",
        "SorcerousSpellfire",
        "WayOfMercy",
        "WayOfTheElements",
        "WayOfTheMysticArts",
        "WayOfTheShadow",
        "WizardConjurer",
        "WizardDiviner",
        "WizardTransmuter"
    ];

    // subclasses that have a 2024 entry in the compendium but whose 2024 features are not built yet: they stay
    // available in every mode with their 2014 features instead of vanishing from the 2024 modes
    private static readonly HashSet<string> SubclassesPending2024 =
    [
    ];

    // subclasses whose 2024 version is a feature swap on the same definition (see BuildFeatureSwaps)
    private static readonly HashSet<string> SubclassesWithFeatureSwap = 
        ["CircleLand", "CircleOfTheNight", "CollegeOfGuts", "CollegeOfLore", "SorcerousDraconicBloodline", "SorcerousWildMagic", "DomainLife", "DomainSun", "DomainMischief", "OathOfAncients", "OathOfDevotion", "PathBerserker", "PatronArchfey", "PatronCelestial", "PatronFiend", "RangerGloomStalker", "RangerHunter", "InnovationArmor", "InnovationArtillerist", "InnovationWeapon", "RoguishArcaneScoundrel", "RoguishSwashbuckler", "MartialForceKnight", "MartialSpellShield", "MartialTactician", "PathOfTheSpirits", "RoguishThief", "TraditionOpenHand", "MartialArcaneArcher"];

    // subclasses with a 2014 and a 2024 feature set on the same definition: always available,
    // the registered action is called with true to apply the 2024 features and false for the 2014 ones
    private static readonly Dictionary<string, Action<bool>> SwappableSubclasses = new()
    {
        { "MartialChampion", Apply2024Champion },
        { "WizardAbjuration", Apply2024Abjurer },
        { "WizardEvocation", Apply2024Evoker },
        { "SorcerousDraconicBloodline", Apply2024Draconic },
        { "SorcerousWildMagic", Subclasses.SorcerousWildMagic.Switch2024 }
    };

    private static bool _initialized;

    // vanilla subclass name -> every list (subclass choice features and deities) that offers it
    private static readonly Dictionary<string, List<List<string>>> VanillaContainers = [];

    // vanilla subclass name -> class that offers it
    private static readonly Dictionary<string, CharacterClassDefinition> VanillaClasses = [];

    // names of the vanilla subclasses offered by a list before the mod added or removed anything
    private static readonly List<(List<string> List, string[] Names)> Snapshot = [];

    internal static int Mode => Main.Settings.SubclassEditionMode;

    internal static bool Uses2024 => Mode != Mode2014;

    internal static void RegisterSwappableSubclass(string subclassName, Action<bool> apply)
    {
        SwappableSubclasses[subclassName] = apply;
    }

    internal static bool IsAvailable(string subclassName)
    {
        if (SwappableSubclasses.ContainsKey(subclassName) ||
            SubclassesWithFeatureSwap.Contains(subclassName) ||
            SubclassesPending2024.Contains(subclassName))
        {
            return true;
        }

        if (Subclasses2024.Contains(subclassName))
        {
            return Mode != Mode2014;
        }

        // not in the 2024 compendium: treated as 2014
        return Mode != Mode2024;
    }

    // called before the mod registers its own subclasses so the vanilla lists are still untouched
    internal static void TakeSnapshot()
    {
        foreach (var choice in DatabaseRepository.GetDatabase<FeatureDefinitionSubclassChoice>())
        {
            Snapshot.Add((choice.Subclasses, choice.Subclasses.ToArray()));
        }

        foreach (var deity in DatabaseRepository.GetDatabase<DeityDefinition>())
        {
            Snapshot.Add((deity.Subclasses, deity.Subclasses.ToArray()));
        }
    }

    // called once every mod subclass is registered
    internal static void Initialize()
    {
        var modSubclasses = SubclassesContext.KlassListContextTab.Values
            .SelectMany(x => x.AllSubClasses)
            .Select(x => x.Name)
            .ToHashSet();

        foreach (var (list, names) in Snapshot)
        {
            foreach (var name in names.Where(x => !modSubclasses.Contains(x)))
            {
                if (!VanillaContainers.TryGetValue(name, out var containers))
                {
                    containers = [];
                    VanillaContainers.Add(name, containers);
                }

                containers.Add(list);
            }
        }

        foreach (var klass in DatabaseRepository.GetDatabase<CharacterClassDefinition>())
        {
            foreach (var choice in klass.FeatureUnlocks
                         .Select(x => x.FeatureDefinition)
                         .OfType<FeatureDefinitionSubclassChoice>())
            {
                foreach (var name in Snapshot
                             .Where(x => x.List == choice.Subclasses)
                             .SelectMany(x => x.Names)
                             .Where(VanillaContainers.ContainsKey))
                {
                    VanillaClasses.TryAdd(name, klass);
                }
            }
        }

        // domains offered only through deities
        foreach (var name in VanillaContainers.Keys.Where(x => x.StartsWith("Domain") && !VanillaClasses.ContainsKey(x)))
        {
            VanillaClasses.Add(name, DatabaseHelper.CharacterClassDefinitions.Cleric);
        }

        _initialized = true;
    }

    // applies the current mode: swappable features, vanilla subclass lists, mod subclass lists and hidden classes
    internal static void Refresh()
    {
        if (!_swapsBuilt)
        {
            _swapsBuilt = true;
            BuildFeatureSwaps();
        }

        foreach (var swap in SwappableSubclasses.Values)
        {
            swap(Uses2024);
        }

        foreach (var swap in FeatureSwaps)
        {
            swap.Apply(Uses2024);
        }

        foreach (var context in SubclassesContext.KlassListContextTab.Values)
        {
            context.RefreshVisibility();
        }

        if (!_initialized)
        {
            return;
        }

        foreach (var kvp in VanillaContainers)
        {
            var name = kvp.Key;
            var containers = kvp.Value;
            var available = IsAvailable(name);

            foreach (var list in containers)
            {
                if (available)
                {
                    if (!list.Contains(name))
                    {
                        list.Add(name);
                    }
                }
                else
                {
                    list.Remove(name);
                }
            }
        }

        UpdateClassVisibility();
    }

    // a class with no subclass left to offer is hidden
    internal static void UpdateClassVisibility()
    {
        if (!_initialized)
        {
            return;
        }

        foreach (var klass in DatabaseRepository.GetDatabase<CharacterClassDefinition>())
        {
            // classes without subclasses at all (e.g. custom classes with a single path) are left alone
            if (!SubclassesContext.KlassListContextTab.TryGetValue(klass, out var context))
            {
                continue;
            }

            var enabled = Main.Settings.KlassListSubclassEnabled[klass.Name];
            var hasModSubclass = context.AllSubClasses.Any(x => enabled.Contains(x.Name) && IsAvailable(x.Name));
            var hasVanillaSubclass = VanillaClasses.Any(x => x.Value == klass && IsAvailable(x.Key));

            if (!context.AllSubClasses.Any() && !VanillaClasses.ContainsValue(klass))
            {
                continue;
            }

            klass.GuiPresentation.hidden = !hasModSubclass && !hasVanillaSubclass;
        }
    }

    //
    // feature swaps: the 2014 and 2024 features of one subclass definition, switched by the mode
    //

    private static bool _swapsBuilt;

    private static readonly List<FeatureSwap> FeatureSwaps = [];

    // the level at which a 2024 subclass is chosen and gives its first features
    private const int SubclassLevel2024 = 3;

    // true for the unlocks of the 2024 features: the settings that move the subclass choice level (and the features
    // of the subclasses with it) must leave them at level 3 while the 2024 version is active
    internal static bool IsPinnedTo2024Level(FeatureUnlockByLevel unlock)
    {
        return Uses2024 && FeatureSwaps.Any(x => x.Only2024.Contains(unlock) || x.Pinned2024.Contains(unlock));
    }

    private sealed class FeatureSwap(CharacterSubclassDefinition subclass)
    {
        internal CharacterSubclassDefinition Subclass => subclass;

        // unlocks that exist only in the 2014 version (the original instances, so level shifts made by other
        // settings keep applying to them)
        internal readonly List<FeatureUnlockByLevel> Only2014 = [];

        // unlocks that exist only in the 2024 version
        internal readonly List<FeatureUnlockByLevel> Only2024 = [];

        // unlocks that exist in both versions at a different level
        internal readonly List<(FeatureUnlockByLevel Unlock, int Level2014, int Level2024)> Relevel = [];

        // shared unlocks that are granted at level 3 in the 2024 version, whatever the level they have in 2014
        internal readonly List<FeatureUnlockByLevel> Pinned2024 = [];

        // extra work when the version changes
        internal System.Action<bool> Extra;

        internal void Apply(bool is2024)
        {
            // every 2024 subclass starts at level 3: a 2024 feature is never granted at level 1 or 2, whatever
            // level the 2014 feature it replaces had
            foreach (var unlock in Only2024.Where(x => x.level < SubclassLevel2024))
            {
                unlock.level = SubclassLevel2024;
            }

            Extra?.Invoke(is2024);

            subclass.FeatureUnlocks.RemoveAll(x => Only2014.Contains(x) || Only2024.Contains(x));
            subclass.FeatureUnlocks.AddRange(is2024 ? Only2024 : Only2014);

            foreach (var (unlock, level2014, level2024) in Relevel)
            {
                unlock.level = is2024 ? level2024 : level2014;
            }

            subclass.FeatureUnlocks.Sort(Sorting.CompareFeatureUnlock);
        }
    }

    private static FeatureUnlockByLevel FindUnlock(CharacterSubclassDefinition subclass, string featureNamePart)
    {
        var unlock = subclass.FeatureUnlocks.FirstOrDefault(x => x.FeatureDefinition.Name.Contains(featureNamePart));

        if (unlock == null)
        {
            Main.Error($"SubclassEdition: {subclass.Name} has no feature containing '{featureNamePart}'.");
        }

        return unlock;
    }

    // first spell found among the given names: the first one is the 2024 spell, the next ones are substitutes
    private static SpellDefinition FindSpell(params string[] names)
    {
        var db = DatabaseRepository.GetDatabase<SpellDefinition>();

        foreach (var name in names)
        {
            if (db.TryGetElement(name, out var spell))
            {
                return spell;
            }
        }

        Main.Error($"SubclassEdition: none of the spells {string.Join(", ", names)} exist.");

        return null;
    }

    private static AutoPreparedSpellsGroup SpellGroup(int classLevel, SpellDefinition[] spells)
    {
        return new AutoPreparedSpellsGroup { ClassLevel = classLevel, SpellsList = [.. spells] };
    }

    private static SpellDefinition[] Spells(params string[][] nameOptions)
    {
        return nameOptions.Select(x => FindSpell(x)).Where(x => x).ToArray();
    }

    // replaces the feature that grants the always prepared spells by a 2024 copy with the 2024 spell groups
    private static void AddAutoPreparedSpellsSwap(
        string subclassName,
        string featureNamePart,
        params AutoPreparedSpellsGroup[] groups)
    {
        if (!DatabaseRepository.GetDatabase<CharacterSubclassDefinition>().TryGetElement(subclassName, out var subclass))
        {
            return;
        }

        var unlock2014 = FindUnlock(subclass, featureNamePart);

        if (unlock2014 == null)
        {
            return;
        }

        var feature2014 = (FeatureDefinitionAutoPreparedSpells)unlock2014.FeatureDefinition;
        var feature2024 = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create(feature2014, $"{feature2014.Name}2024")
            .SetPreparedSpellGroups(groups)
            .AddToDB();

        var swap = GetOrCreateSwap(subclass);

        swap.Only2014.Add(unlock2014);
        swap.Only2024.Add(new FeatureUnlockByLevel(feature2024, unlock2014.Level));
    }

    private static FeatureSwap GetOrCreateSwap(CharacterSubclassDefinition subclass)
    {
        var swap = FeatureSwaps.FirstOrDefault(x => x.Subclass == subclass);

        if (swap != null)
        {
            return swap;
        }

        swap = new FeatureSwap(subclass);
        FeatureSwaps.Add(swap);

        return swap;
    }

    // Warlock patrons: the 2024 patron spells are always prepared at warlock levels 3, 5, 7 and 9, in place of
    // the 2014 expanded spell list. Spells the game doesn't have are swapped for ones of the same level.
    private static FeatureUnlockByLevel AddPatronSpellsSwap(
        CharacterSubclassDefinition patron,
        string patronName,
        params AutoPreparedSpellsGroup[] groups)
    {
        var expandedSpells = FindUnlock(patron, "ExpandedSpells");

        if (expandedSpells == null)
        {
            return null;
        }

        var name = $"AutoPreparedSpellsPatron{patronName}2024";
        var feature = FeatureDefinitionAutoPreparedSpellsBuilder
            .Create(name)
            .SetGuiPresentation(name, Category.Feature)
            .SetAutoTag("Patron")
            .SetPreparedSpellGroups(groups)
            .SetSpellcastingClass(DatabaseHelper.CharacterClassDefinitions.Warlock)
            .AddToDB();

        // the subclass selection screen doesn't scroll, so spells are listed on one line by warlock level
        feature.GuiPresentation.description = Gui.Format(
            "Feature/&AutoPreparedSpellsPatron2024Description",
            string.Join("; ", groups.Select(x => Gui.Format(
                "Feature/&AutoPreparedSpellsPatron2024LevelFormat",
                x.ClassLevel.ToString(), string.Join(", ", x.SpellsList.Select(y => y.FormatTitle()))))));

        var swap = GetOrCreateSwap(patron);
        var unlock = new FeatureUnlockByLevel(feature, expandedSpells.Level);

        swap.Only2014.Add(expandedSpells);
        swap.Only2024.Add(unlock);

        return unlock;
    }

    private static void BuildWarlockPatronSwaps()
    {
        var subclassDb = DatabaseRepository.GetDatabase<CharacterSubclassDefinition>();

        // Archfey Patron. Phantasmal Force, Blink, Plant Growth and Seeming do not exist in the game: Mirror Image,
        // Haste, Conjure Animals and Mantle of Thorns replace them. Steps of the Fey is Misty Step without a slot
        // (Charisma modifier uses, long rest) without its Refreshing Step and Taunting Step options. Bewitching Magic
        // is a 2024 level 14 feature. Fey Presence and Dark Delirium are 2014 only. Misty Escape and Beguiling
        // Defenses are still the 2014 versions.
        if (subclassDb.TryGetElement("PatronArchfey", out var archfey))
        {
            var spells = AddPatronSpellsSwap(
                archfey,
                "Archfey",
                SpellGroup(3, Spells(["CalmEmotions"], ["FaerieFire"], ["MistyStep"],
                    ["PhantasmalForce", "MirrorImage"], ["Sleep"])),
                SpellGroup(5, Spells(["Blink", "Haste"], ["PlantGrowth", "ConjureAnimals"])),
                SpellGroup(7, Spells(["DominateBeast"], ["GreaterInvisibility"])),
                SpellGroup(9, Spells(["DominatePerson"], ["Seeming", "MantleOfThorns"])));

            if (spells != null && FindSpell("MistyStep") is { } mistyStep)
            {
                var stepsOfTheFey = FeatureDefinitionPowerBuilder
                    .Create("PowerPatronArchfeyStepsOfTheFey")
                    .SetGuiPresentation(Category.Feature, mistyStep)
                    .SetUsesAbilityBonus(ActivationTime.BonusAction, RechargeRate.LongRest, AttributeDefinitions.Charisma)
                    .SetEffectDescription(EffectDescriptionBuilder.Create(mistyStep).Build())
                    .AddToDB();

                var swap = GetOrCreateSwap(archfey);

                swap.Only2024.Add(new FeatureUnlockByLevel(stepsOfTheFey, spells.Level));
                swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionWarlock.BuildBewitchingMagic(), 14));

                foreach (var part in new[] { "FeyPresence", "DarkDelirium" })
                {
                    foreach (var unlock in archfey.FeatureUnlocks
                                 .Where(x => x.FeatureDefinition.Name.Contains(part))
                                 .ToArray())
                    {
                        swap.Only2014.Add(unlock);
                    }
                }
            }
        }

        // Celestial Patron. Summon Celestial does not exist in the game: Flame Strike replaces it. The other 2024
        // features are close to the ones this patron already has.
        if (subclassDb.TryGetElement("PatronCelestial", out var celestial))
        {
            AddPatronSpellsSwap(
                celestial,
                "Celestial",
                SpellGroup(3, Spells(["Aid"], ["CureWounds"], ["GuidingBolt"], ["LesserRestoration"])),
                SpellGroup(5, Spells(["Daylight"], ["Revivify"])),
                SpellGroup(7, Spells(["GuardianOfFaith"], ["WallOfFire"])),
                SpellGroup(9, Spells(["GreaterRestoration"], ["SummonCelestial", "FlameStrike"])));

            // Searing Vengeance 2024 also works for allies within 60 feet and blinds until the end of the turn
            var searingVengeance = FindUnlock(celestial, "SearingVengeance");

            if (searingVengeance != null)
            {
                var celestialSwap = GetOrCreateSwap(celestial);

                celestialSwap.Only2014.Add(searingVengeance);
                celestialSwap.Only2024.Add(
                    new FeatureUnlockByLevel(PatronCelestial.PowerSearingVengeance2024, searingVengeance.Level));
            }
        }

        // Fiend Patron. Suggestion and Geas do not exist in the game: Blindness and Flame Strike replace them.
        // Dark One's Own Luck is the 2024 version; Dark One's Blessing, Fiendish Resilience and Hurl Through Hell are
        // still the 2014 versions.
        if (subclassDb.TryGetElement("PatronFiend", out var fiend))
        {
            var luck2014 = FindUnlock(fiend, "DarkOnesOwnLuck");

            if (luck2014 != null)
            {
                var fiendSwap = GetOrCreateSwap(fiend);

                fiendSwap.Only2014.Add(luck2014);
                fiendSwap.Only2024.Add(
                    new FeatureUnlockByLevel(SubclassEditionWarlock.BuildDarkOnesOwnLuck(), luck2014.Level));
            }

            AddPatronSpellsSwap(
                fiend,
                "Fiend",
                SpellGroup(3, Spells(["BurningHands"], ["Command", "Bane"], ["ScorchingRay"],
                    ["Suggestion", "Blindness"])),
                SpellGroup(5, Spells(["Fireball"], ["StinkingCloud"])),
                SpellGroup(7, Spells(["FireShield"], ["WallOfFire"])),
                SpellGroup(9, Spells(["Geas", "FlameStrike"], ["InsectPlague"])));
        }
    }

    // Lore: Cutting Words is a Reaction that cuts an attack roll or ability check (damage rolls are not supported) and
    // Peerless Skill adds the Bardic Inspiration die to your own failed check or attack. Valor: Battle Magic (a bonus
    // action weapon attack after casting a spell) replaces Gut Deflection. Combat Inspiration works through the Bardic Inspiration condition
    private static void BuildBardCollegeSwaps()
    {
        var subclassDb = DatabaseRepository.GetDatabase<CharacterSubclassDefinition>();

        if (subclassDb.TryGetElement("CollegeOfLore", out var lore))
        {
            var cuttingWords = lore.FeatureUnlocks.FirstOrDefault(x =>
                x.Level == 3 && x.FeatureDefinition.Name.Contains("CuttingWords"));
            var peerless = lore.FeatureUnlocks.Where(x => x.Level == 14).ToList();

            var swap = GetOrCreateSwap(lore);

            if (cuttingWords != null)
            {
                swap.Only2014.Add(cuttingWords);
                swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionBard.BuildCuttingWords(), 3));
            }
            else
            {
                Main.Error("SubclassEdition: CollegeOfLore has no Cutting Words feature.");
            }

            // Magical Discoveries: two spells from the Cleric, Druid or Wizard spell lists only
            var secrets = lore.FeatureUnlocks.FirstOrDefault(x =>
                x.FeatureDefinition.Name == "PointPoolCollegeLoreAdditionalMagicalSecrets");

            if (secrets != null)
            {
                var discoveriesList = SpellListDefinitionBuilder
                    .Create(DatabaseHelper.SpellListDefinitions.SpellListWizard, "SpellListCollegeOfLoreMagicalDiscoveries")
                    .ClearSpells()
                    .AddToDB();

                for (var level = 0; level <= 9; level++)
                {
                    discoveriesList.SpellsByLevel[level].Spells.SetRange(
                        new[]
                            {
                                DatabaseHelper.SpellListDefinitions.SpellListCleric, DatabaseHelper.SpellListDefinitions.SpellListDruid,
                                DatabaseHelper.SpellListDefinitions.SpellListWizard
                            }
                            .SelectMany(x => x.SpellsByLevel.Where(y => y.Level == level).SelectMany(y => y.Spells))
                            .Distinct()
                            .OrderBy(x => x.Name));
                }

                discoveriesList.hasCantrips = true;
                discoveriesList.maxSpellLevel = 9;

                // keep the level limits of the original pool: resetting them to 0 left nothing to choose from
                var originalPool = (FeatureDefinitionPointPool)secrets.FeatureDefinition;
                var discoveries = FeatureDefinitionPointPoolBuilder
                    .Create(originalPool, "PointPoolCollegeOfLoreMagicalDiscoveries2024")
                    .SetGuiPresentation(Category.Feature)
                    .SetSpellOrCantripPool(HeroDefinitions.PointsPoolType.Spell, 2, discoveriesList,
                        originalPool.ExtraSpellsTag, originalPool.MinSpellLevel, originalPool.MaxSpellLevel,
                        originalPool.RitualOnly)
                    .AddToDB();

                swap.Only2014.Add(secrets);
                swap.Only2024.Add(new FeatureUnlockByLevel(discoveries, secrets.Level));
            }
            else
            {
                Main.Error("SubclassEdition: CollegeOfLore has no Additional Magical Secrets feature.");
            }

            if (peerless.Count > 0)
            {
                swap.Only2014.AddRange(peerless);
                swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionBard.BuildPeerlessSkill(), 14));
            }
            else
            {
                Main.Error("SubclassEdition: CollegeOfLore has no level 14 feature.");
            }
        }

        if (subclassDb.TryGetElement("CollegeOfGuts", out var valor))
        {
            var deflection = FindUnlock(valor, "ArcaneDeflection");

            if (deflection != null)
            {
                var battleMagic = FeatureDefinitionFeatureSetBuilder
                    .Create("FeatureSetCollegeOfGutsBattleMagic")
                    .SetGuiPresentation(Category.Feature)
                    .AddFeatureSet(Subclasses.CommonBuilders.FeatureCasterFightingBattleMagic2024)
                    .AddToDB();
                var swap = GetOrCreateSwap(valor);

                swap.Only2014.Add(deflection);
                swap.Only2024.Add(new FeatureUnlockByLevel(battleMagic, deflection.Level));
                swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionBard.BuildCombatInspiration(), 3));
            }
        }
    }

    // Draconic Sorcery: the 2024 spell list (Arcane Eye, Charm Monster, Legend Lore and Summon Dragon do
    // not exist in the game; See Invisibility and Charm Person stand in for the first two, the other
    // two are skipped), Charisma in the armor class and no Draconic Presence (Dragon Companion needs Summon Dragon)
    private static void BuildSorcererSwaps()
    {
        if (!DatabaseRepository.GetDatabase<CharacterSubclassDefinition>()
                .TryGetElement("SorcerousDraconicBloodline", out var draconic))
        {
            return;
        }

        AddAutoPreparedSpellsSwap(
            "SorcerousDraconicBloodline",
            "AutoPreparedSpells",
            SpellGroup(3, Spells(["ChromaticOrb"], ["CommandSpell", "Command"], ["AlterSelf", "EnlargeReduce"],
                ["DragonsBreathSpell"])),
            SpellGroup(5, Spells(["Fear"], ["Fly"])),
            SpellGroup(7, Spells(["ArcaneEye", "SeeInvisibility"], ["CharmMonster", "CharmPerson"])));

        var presence = draconic.FeatureUnlocks.FirstOrDefault(x =>
            x.FeatureDefinition.Name.Contains("DraconicBloodlinePresence"));

        if (presence != null)
        {
            GetOrCreateSwap(draconic).Only2014.Add(presence);
        }

        // Wild Magic Sorcery: Tamed Surge (level 18) replaces Spell Bombardment
        if (DatabaseRepository.GetDatabase<CharacterSubclassDefinition>()
            .TryGetElement("SorcerousWildMagic", out var wildMagic))
        {
            var bombardment = FindUnlock(wildMagic, "SpellBombardment");

            if (bombardment != null)
            {
                var wildMagicSwap = GetOrCreateSwap(wildMagic);

                wildMagicSwap.Only2014.Add(bombardment);
                wildMagicSwap.Only2024.Add(new FeatureUnlockByLevel(Subclasses.SorcerousWildMagic.PowerTamedSurge2024, 18));
            }
        }
    }

    // Moon: 2024 Circle Forms (Temporary Hit Points, Armor Class and Challenge Rating),
    // Moon: 2024 Circle Forms (level 3: Temporary Hit Points, Armor Class and Challenge Rating),
    // Circle of the Moon spells, Moonlight Step (also with a spell slot, with Shared Moonlight) and Lunar Radiance
    // (a toggle) and Lunar Form (Improved Circle Forms only has the Wisdom to Constitution saves). Combat Healing, Primal Strike, Elemental Forms and Monstrous Forms are
    // 2014 only. Land: four land types (chosen once, not on every Long Rest), Land's Aid, Nature's Ward (Poison immunity
    // and the land resistance) and a reduced Nature's Sanctuary; no Land's Stride; Natural Recovery stays 2014
    private static void BuildDruidSwaps()
    {
        var subclassDb = DatabaseRepository.GetDatabase<CharacterSubclassDefinition>();

        if (subclassDb.TryGetElement("CircleOfTheNight", out var moon))
        {
            var swap = GetOrCreateSwap(moon);

            swap.Only2014.AddRange(moon.FeatureUnlocks.Where(x =>
                x.FeatureDefinition.Name.Contains("WildShapeHealing") ||
                x.FeatureDefinition.Name.Contains("WildShapeImprovedHealing") ||
                x.FeatureDefinition.Name.Contains("WildShapeSuperiorHealing") ||
                x.FeatureDefinition.Name.Contains("WildShapeMasterfulHealing") ||
                x.FeatureDefinition.Name.Contains("PrimalStrike") ||
                x.FeatureDefinition.Name.Contains("ElementalForms") ||
                x.FeatureDefinition.Name.Contains("MonstrousForms")));

            // Combat Wild Shape (the form list and the bonus action Wild Shape) stays in the 2024 version, from level 3
            swap.Pinned2024.AddRange(moon.FeatureUnlocks.Where(x =>
                x.Level <= 3 && !swap.Only2014.Contains(x) && !swap.Only2024.Contains(x)));

            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionDruid.BuildCircleForms(), 3));
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionDruid.BuildImprovedCircleForms(), 6));
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionDruid.BuildMoonlightStep(), 10));
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionDruid.BuildLunarForm(), 14));
            swap.Extra = is2024 =>
            {
                SubclassEditionDruid.ApplyCircleFormsChallengeRating(is2024);

                foreach (var unlock in swap.Pinned2024)
                {
                    unlock.level = is2024 || Main.Settings.EnableDruidToLearnCircleAtLevel3 ? 3 : 2;
                }
            };

            if (FindSpell("StarryWisp") is { } starryWisp)
            {
                swap.Only2024.Add(new FeatureUnlockByLevel(
                    FeatureDefinitionBonusCantripsBuilder
                        .Create("BonusCantripsCircleOfTheNightStarryWisp2024")
                        .SetGuiPresentationNoContent(true)
                        .SetBonusCantrips(starryWisp)
                        .AddToDB(),
                    3));
            }

            foreach (var (level, spells) in new[]
                     {
                         (3, Spells(["CureWounds"], ["Moonbeam", "MoonBeam"], ["StarryWisp"])),
                         (5, Spells(["ConjureAnimals"])),
                         (7, Spells(["FountOfMoonlight"])),
                         (9, Spells(["MassCureWounds"]))
                     })
            {
                var autoPrepared = FeatureDefinitionAutoPreparedSpellsBuilder
                    .Create($"AutoPreparedSpellsCircleOfTheNight{level:D2}2024")
                    .SetGuiPresentation("AutoPreparedSpellsCircleOfTheNight2024", Category.Feature)
                    .SetAutoTag("Circle")
                    .SetPreparedSpellGroups(SpellGroup(level, spells))
                    .SetSpellcastingClass(DatabaseHelper.CharacterClassDefinitions.Druid)
                    .AddToDB();

                swap.Only2024.Add(new FeatureUnlockByLevel(autoPrepared, level));
            }
        }

        if (subclassDb.TryGetElement("CircleLand", out var land))
        {
            var swap = GetOrCreateSwap(land);
            var circleSpells = land.FeatureUnlocks.FirstOrDefault(x =>
                x.FeatureDefinition.Name == "FeatureSetCircleLandCircleSpells");
            var ward = land.FeatureUnlocks.FirstOrDefault(x =>
                x.FeatureDefinition.Name == "FeatureSetCircleLandNaturesWard");
            var stride = land.FeatureUnlocks.FirstOrDefault(x =>
                x.FeatureDefinition.Name == "FeatureSetCircleLandLandsStride");
            var sanctuary = land.FeatureUnlocks.FirstOrDefault(x =>
                x.FeatureDefinition.Name == "PowerDruidCircleLandNaturesSanctuary");

            if (circleSpells != null)
            {
                swap.Only2014.Add(circleSpells);
                swap.Only2024.Add(new FeatureUnlockByLevel(
                    SubclassEditionDruid.BuildLandChoice(
                        names => names.Select(n => FindSpell(n)).Where(x => x).ToArray(), SpellGroup),
                    circleSpells.Level));
                swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionDruid.BuildLandSpells(), circleSpells.Level));
                swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionDruid.BuildChangeLand(), 3));
            }

            if (ward != null)
            {
                swap.Only2014.Add(ward);
                swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionDruid.BuildNaturesWard(), ward.Level));
            }

            if (stride != null)
            {
                swap.Only2014.Add(stride);
            }

            if (sanctuary != null)
            {
                swap.Only2014.Add(sanctuary);
                swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionDruid.BuildNaturesSanctuary(), 14));
            }

            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionDruid.BuildNaturalRecoveryFreeCast(), 6));
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionDruid.BuildLandsAid(), 3));
        }
    }

    // Gloom Stalker and Hunter. Disguise Self, Rope Trick and Seeming do not exist in the game: the spells the
    // subclass already had (Detect Evil and Good, Misty Step, Far Step) stay as the closest equivalents
    private static void BuildRangerSwaps()
    {
        var subclassDb = DatabaseRepository.GetDatabase<CharacterSubclassDefinition>();

        if (subclassDb.TryGetElement("RangerGloomStalker", out var gloom))
        {
            var swap = GetOrCreateSwap(gloom);

            void Replace(string featureNamePart, FeatureDefinition feature2024)
            {
                var unlock = FindUnlock(gloom, featureNamePart);

                if (unlock == null)
                {
                    return;
                }

                swap.Only2014.Add(unlock);
                swap.Only2024.Add(new FeatureUnlockByLevel(feature2024, unlock.Level));
            }

            Replace("DreadAmbusher", SubclassEditionRanger.BuildDreadAmbusher());
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionRanger.BuildDreadfulStrike(), 3));
            Replace("UmbralSight", SubclassEditionRanger.BuildUmbralSight());
            Replace("IronMind", SubclassEditionRanger.BuildIronMind());
            Replace("StalkersFlurry", SubclassEditionRanger.BuildStalkersFlurry());
            Replace("ShadowyDodge", SubclassEditionRanger.BuildShadowyDodge());
        }

        if (subclassDb.TryGetElement("RangerHunter", out var hunter))
        {
            var swap = GetOrCreateSwap(hunter);

            void Replace(string featureNamePart, FeatureDefinition feature2024)
            {
                var unlock = FindUnlock(hunter, featureNamePart);

                if (unlock == null)
                {
                    return;
                }

                swap.Only2014.Add(unlock);
                swap.Only2024.Add(new FeatureUnlockByLevel(feature2024, unlock.Level));
            }

            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionRanger.BuildHuntersLore(), 3));
            Replace("HuntersPrey",
                SubclassEditionRanger.BuildOptionSetWithout(
                    DatabaseRepository.GetDatabase<FeatureDefinitionFeatureSet>().GetElement("FeatureSetHunterHuntersPrey"),
                    "FeatureSetHunterHuntersPrey2024", "GiantKiller"));
            Replace("DefensiveTactics",
                SubclassEditionRanger.BuildOptionSetWithout(
                    DatabaseRepository.GetDatabase<FeatureDefinitionFeatureSet>().GetElement("FeatureSetHunterDefensiveTactics"),
                    "FeatureSetHunterDefensiveTactics2024", "SteelWill"));
            Replace("MultiAttack", SubclassEditionRanger.BuildSuperiorHuntersPrey());
            Replace("SuperiorHuntersDefense", SubclassEditionRanger.BuildSuperiorHuntersDefense());
        }
    }

    // Armorer, Artillerist and Battle Smith (Eberron: Forge of the Artificer). Passwall, Shining Smite, Conjure
    // Barrage do not exist in the game: Far Step, Branding Smite and Lightning Arrow are the closest equivalents
    private static void BuildInventorSwaps()
    {
        var subclassDb = DatabaseRepository.GetDatabase<CharacterSubclassDefinition>();

        AddAutoPreparedSpellsSwap(
            "InnovationArmor",
            "AutoPreparedSpells",
            SpellGroup(3, Spells(["MagicMissile"], ["Thunderwave"])),
            SpellGroup(5, Spells(["MirrorImage"], ["Shatter"])),
            SpellGroup(9, Spells(["HypnoticPattern"], ["LightningBolt"])),
            SpellGroup(13, Spells(["FireShield"], ["GreaterInvisibility"])),
            SpellGroup(17, Spells(["Passwall", "FarStep"], ["WallOfForce"])));

        AddAutoPreparedSpellsSwap(
            "InnovationArtillerist",
            "AutoPreparedSpells",
            SpellGroup(3, Spells(["Shield"], ["Thunderwave"])),
            SpellGroup(5, Spells(["ScorchingRay"], ["Shatter"])),
            SpellGroup(9, Spells(["Fireball"], ["WindWall"])),
            SpellGroup(13, Spells(["IceStorm"], ["WallOfFire"])),
            SpellGroup(17, Spells(["ConeOfCold"], ["WallOfForce"])));

        AddAutoPreparedSpellsSwap(
            "InnovationWeapon",
            "AutoPreparedSpells",
            SpellGroup(3, Spells(["Heroism"], ["Shield"])),
            SpellGroup(5, Spells(["ShiningSmite", "BrandingSmite"], ["WardingBond"])),
            SpellGroup(9, Spells(["AuraOfVitality"], ["ConjureBarrage", "LightningArrow"])),
            SpellGroup(13, Spells(["AuraOfPurity", "AuraOfPerseverance"], ["FireShield"])),
            SpellGroup(17, Spells(["BanishingSmite"], ["MassCureWounds"])));

        // Armorer
        if (subclassDb.TryGetElement("InnovationArmor", out var armorer))
        {
            var swap = GetOrCreateSwap(armorer);
            var perfected = FindUnlock(armorer, "PerfectedArmor");

            if (perfected != null)
            {
                swap.Only2014.Add(perfected);
                swap.Only2024.Add(new FeatureUnlockByLevel(
                    SubclassEditionInventor.BuildPerfectedArmor(InnovationArmor.InInfiltratorMode), perfected.Level));
            }

            var previous = swap.Extra;

            swap.Extra = is2024 =>
            {
                previous?.Invoke(is2024);
                var modes = SubclassEditionInventor.Find<FeatureDefinitionFeatureSet>("FeatureSetInnovationArmorModes");

                SubclassEditionInventor.SwapDescription(modes, is2024);

                // Dreadnaught is a 2024 model
                foreach (var feature in SubclassEditionArmorer.Features2024)
                {
                    modes.FeatureSet.Remove(feature);

                    if (is2024)
                    {
                        modes.FeatureSet.Add(feature);
                    }
                }
                SubclassEditionInventor.SwapDescription(
                    SubclassEditionInventor.Find<FeatureDefinitionPower>("PowerInnovationArmorDefensiveField"),
                    is2024);
                SubclassEditionInventor.SwapDescription(
                    SubclassEditionInventor.Find<FeatureDefinitionPowerUseModifier>(
                        "PowerUseModifierInventorInfusionPoolArmorModification"),
                    is2024);
            };
        }

        // Artillerist
        if (subclassDb.TryGetElement("InnovationArtillerist", out var artillerist))
        {
            var swap = GetOrCreateSwap(artillerist);
            var previous = swap.Extra;

            swap.Extra = is2024 =>
            {
                previous?.Invoke(is2024);
                SubclassEditionInventor.ApplyArtilleristNumbers(is2024);

                foreach (var name in new[]
                         {
                             "FeatureSetInnovationArtilleristArcaneFirearm",
                             "FeatureSetInnovationArtilleristExplosiveCannon",
                             "FeatureSetInnovationArtilleristFortifiedPosition"
                         })
                {
                    SubclassEditionInventor.SwapDescription(
                        SubclassEditionInventor.Find<FeatureDefinitionFeatureSet>(name), is2024);
                }

                SubclassEditionInventor.SwapDescription(
                    SubclassEditionInventor.Find<FeatureDefinitionPower>("PowerInnovationArtilleristEldritchCannonDetonate"),
                    is2024);
                SubclassEditionInventor.SwapDescription(
                    SubclassEditionInventor.Find<FeatureDefinitionPower>("PowerInnovationArtilleristProtector"),
                    is2024);
            };
        }

        // Battle Smith
        if (subclassDb.TryGetElement("InnovationWeapon", out var battleSmith))
        {
            var swap = GetOrCreateSwap(battleSmith);
            var improved = FindUnlock(battleSmith, "ImprovedDefender");

            if (improved != null)
            {
                swap.Only2014.Add(improved);
                swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionInventor.BuildImprovedDefender(), improved.Level));
            }

            var armorClass = SubclassEditionInventor.BuildSteelDefenderArmorClass();
            var deflection = SubclassEditionInventor.BuildImprovedDeflection();
            var (rendIntelligence, rendFlat) = SubclassEditionInventor.BuildRendDamage();
            var previous = swap.Extra;

            swap.Extra = is2024 =>
            {
                previous?.Invoke(is2024);

                var affinity = SubclassEditionInventor.Find<FeatureDefinitionSummoningAffinity>(
                    "SummoningAffinityInnovationWeaponSummonSteelDefender");

                if (!affinity)
                {
                    return;
                }

                SubclassEditionInventor.SwapDescription(
                    SubclassEditionInventor.Find<FeatureDefinitionPower>("PowerInnovationWeaponSteelDefenderRepair"),
                    is2024);

                foreach (var condition in new[] { armorClass, deflection, rendIntelligence, rendFlat })
                {
                    affinity.AddedConditions.Remove(condition);

                    if (is2024)
                    {
                        affinity.AddedConditions.Add(condition);
                    }
                }

                // Rend damage is 1d8 + 2 + Intelligence modifier instead of + proficiency bonus
                var proficiencyBonus = SubclassEditionInventor.Find<ConditionDefinition>(
                    "ConditionInnovationWeaponSummonSteelDefenderProficiencyBonus");

                if (proficiencyBonus)
                {
                    affinity.AddedConditions.Remove(proficiencyBonus);

                    if (!is2024)
                    {
                        affinity.AddedConditions.Add(proficiencyBonus);
                    }
                }
            };
        }
    }

    // Arcane Trickster (Arcane Scoundrel): the 2024 Magical Ambush (level 9) and Spell Thief (level 17) replace Distracting
    // Ambush, Arcane Backslash and Essence Theft. Arcana training and Guileful Casting are 2014 only. Mage Hand Legerdemian
    // and Versatile Trickster need Mage Hand, which the game doesn't have, so they are not built
    private static void BuildRogueSwaps()
    {
        if (!DatabaseRepository.GetDatabase<CharacterSubclassDefinition>()
                .TryGetElement("RoguishArcaneScoundrel", out var scoundrel))
        {
            return;
        }

        var swap = GetOrCreateSwap(scoundrel);

        swap.Extra = is2024 =>
            SetSubclassText(scoundrel, is2024, "RoguishArcaneScoundrel", "RoguishArcaneScoundrel2024");

        swap.Only2014.AddRange(scoundrel.FeatureUnlocks.Where(x =>
            x.FeatureDefinition.Name.Contains("Arcana") ||
            x.FeatureDefinition.Name.Contains("GuilefulCasting") ||
            x.FeatureDefinition.Name.Contains("DistractingAmbush") ||
            x.FeatureDefinition.Name.Contains("ArcaneBackslash") ||
            x.FeatureDefinition.Name.Contains("TricksOfTheTrade")));

        // Mage Hand is exclusive to the Arcane Trickster, in both versions
        var mageHand = new FeatureUnlockByLevel(SubclassEditionRogue.BuildMageHandLegerdemian(), 3);

        swap.Only2014.Add(mageHand);
        swap.Only2024.Add(mageHand);
        swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionRogue.BuildMagicalAmbush(), 9));
        swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionRogue.BuildVersatileTrickster(), 13));
        swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionRogue.BuildSpellThief(), 17));
    }

    // Swashbuckler: the 2024 Panache (Goad and Awe Cunning Strike options), Dashing Strikes (Invigorate and Parrying Stance)
    // and Master Duelist replace the 2014 Panache contest, Elegant Maneuver and Master Duelist reroll. Fancy Footwork and
    // Rakish Audacity are the same in both versions
    private static void BuildSwashbucklerSwap()
    {
        if (!DatabaseRepository.GetDatabase<CharacterSubclassDefinition>()
                .TryGetElement("RoguishSwashbuckler", out var swashbuckler))
        {
            return;
        }

        var swap = GetOrCreateSwap(swashbuckler);

        swap.Extra = is2024 =>
        {
            SetSubclassText(swashbuckler, is2024, "RoguishSwashbuckler", "RoguishSwashbuckler2024");
            SubclassEditionSwashbuckler.SetEdition(is2024);
        };

        swap.Only2014.AddRange(swashbuckler.FeatureUnlocks.Where(x => x.Level >= 9));
        swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionSwashbuckler.BuildPanache(), 9));
        swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionSwashbuckler.BuildDashingStrikes(), 13));
        swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionSwashbuckler.BuildMasterDuelist(), 17));
    }

    // Light Domain (on the Sun domain) and Trickery Domain (on the Mischief domain). Arcane Eye, Scrying, Disguise Self, Nondetection and Modify Memory do not exist in the game: Identify Creatures, Dispel Evil and
    // Good, Hideous Laughter, Fear and Mind Twist replace them
    // the 2024 mode shows the 2024 name and description of the subclass
    private static void SetSubclassText(
        CharacterSubclassDefinition subclass, bool is2024, string name2014, string name2024)
    {
        var name = is2024 ? name2024 : name2014;

        subclass.GuiPresentation.title = $"Subclass/&{name}Title";
        subclass.GuiPresentation.description = $"Subclass/&{name}Description";
    }

    private static void BuildClericSwaps()
    {
        var subclassDb = DatabaseRepository.GetDatabase<CharacterSubclassDefinition>();

        if (subclassDb.TryGetElement("DomainSun", out var sun))
        {
            AddAutoPreparedSpellsSwap(
                "DomainSun",
                "AutoPreparedSpells",
                SpellGroup(3, Spells(["BurningHands"], ["FaerieFire"], ["ScorchingRay"], ["SeeInvisibility"])),
                SpellGroup(5, Spells(["Daylight"], ["Fireball"])),
                SpellGroup(7, Spells(["ArcaneEye", "IdentifyCreatures"], ["WallOfFire"])),
                SpellGroup(9, Spells(["FlameStrike"], ["Scrying", "DispelEvilAndGood"])));

            var swap = GetOrCreateSwap(sun);

            swap.Extra = is2024 => SetSubclassText(sun, is2024, "DomainSun", "DomainLight");

            // the 2024 Light Domain only has the features below: every other 2014 Sun feature goes away, except
            // Divine Intervention, which is not a domain feature
            swap.Only2014.AddRange(sun.FeatureUnlocks.Where(x =>
                !swap.Only2014.Contains(x) &&
                !x.FeatureDefinition.Name.Contains("DivineIntervention")));
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionCleric.BuildRadianceOfTheDawn(), 3));
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionCleric.BuildWardingFlare(), 3));
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionCleric.BuildImprovedWardingFlare(), 6));
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionCleric.BuildCoronaOfLight(), 17));
        }

        if (subclassDb.TryGetElement("DomainMischief", out var mischief))
        {
            AddAutoPreparedSpellsSwap(
                "DomainMischief",
                "AutoPreparedSpells",
                SpellGroup(3, Spells(["CharmPerson"], ["DisguiseSelf", "HideousLaughter"], ["Invisibility"],
                    ["PassWithoutTrace"])),
                SpellGroup(5, Spells(["HypnoticPattern"], ["Nondetection", "Fear"])),
                SpellGroup(7, Spells(["Confusion"], ["DimensionDoor"])),
                SpellGroup(9, Spells(["DominatePerson"], ["ModifyMemory", "MindTwist"])));

            var swap = GetOrCreateSwap(mischief);

            swap.Extra = is2024 => SetSubclassText(mischief, is2024, "DomainMischief", "DomainTrickery");

            // the 2024 Trickery Domain only has the features below: every other 2014 Mischief feature goes away,
            // except Divine Intervention, which is not a domain feature
            swap.Only2014.AddRange(mischief.FeatureUnlocks.Where(x =>
                !swap.Only2014.Contains(x) &&
                !x.FeatureDefinition.Name.Contains("DivineIntervention")));
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionCleric.BuildBlessingOfTheTrickster(), 3));
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionCleric.BuildInvokeDuplicity(), 3));
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionCleric.BuildTransposition(), 6));
            swap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionCleric.BuildImprovedDuplicity(), 17));
        }
    }

    private static void BuildFeatureSwaps()
    {
        BuildAncientsSwap();
        BuildWarlockPatronSwaps();
        BuildBardCollegeSwaps();
        BuildSorcererSwaps();
        BuildDruidSwaps();
        BuildRangerSwaps();
        BuildInventorSwaps();
        BuildRogueSwaps();
        BuildSwashbucklerSwap();
        BuildClericSwaps();
        BuildMartialSwaps();

        var subclassDb = DatabaseRepository.GetDatabase<CharacterSubclassDefinition>();

        // Berserker: Retaliation comes at level 10 and Intimidating Presence at level 14 (swapped in 2014)
        if (subclassDb.TryGetElement("PathBerserker", out var berserker))
        {
            var intimidatingPresence = berserker.FeatureUnlocks
                .Where(x => x.FeatureDefinition.Name.Contains("IntimidatingPresence")).ToArray();
            var retaliation = berserker.FeatureUnlocks
                .Where(x => x.FeatureDefinition.Name.Contains("Retaliation")).ToArray();

            if (intimidatingPresence.Length > 0 && retaliation.Length > 0)
            {
                var swap = GetOrCreateSwap(berserker);
                var levelRetaliation = retaliation[0].Level;
                var levelIntimidatingPresence = intimidatingPresence[0].Level;

                foreach (var unlock in retaliation)
                {
                    swap.Relevel.Add((unlock, levelRetaliation, levelIntimidatingPresence));
                }

                // Intimidating Presence: the 2014 version (at its level) or the 2024 one (a Bonus Action that can be
                // restored by expending a use of your Rage) at level 14
                swap.Only2014.AddRange(intimidatingPresence);
                swap.Only2024.Add(
                    new FeatureUnlockByLevel(SubclassEditionBarbarian.BuildBerserkerIntimidatingPresence(), 14));

                // Frenzy: extra damage dice equal to your Rage Damage bonus, no extra attack and no Exhaustion
                var frenzy = berserker.FeatureUnlocks.Where(x => x.FeatureDefinition.Name.Contains("Frenzy")).ToArray();
                var frenzy2024 = SubclassEditionInventor.Find<FeatureDefinition>("AdditionalDamagePathOfTheRavagerFrenzy");

                if (frenzy.Length > 0 && frenzy2024)
                {
                    swap.Only2014.AddRange(frenzy);
                    swap.Only2024.Add(new FeatureUnlockByLevel(frenzy2024, frenzy[0].Level));
                }
                else
                {
                    Main.Error("SubclassEdition: PathBerserker Frenzy not found.");
                }
            }
            else
            {
                Main.Error("SubclassEdition: PathBerserker Retaliation / Intimidating Presence not found.");
            }
        }

        // Life Domain: 2024 domain spells, and no bonus Heavy Armor proficiency
        if (subclassDb.TryGetElement("DomainLife", out var life))
        {
            AddAutoPreparedSpellsSwap(
                "DomainLife",
                "AutoPreparedSpells",
                SpellGroup(3, Spells(["Aid"], ["Bless"], ["CureWounds"], ["LesserRestoration"])),
                SpellGroup(5, Spells(["MassHealingWord"], ["Revivify"])),
                SpellGroup(7, [SpellsContext.AuraOfLife, .. Spells(["DeathWard"])]),
                SpellGroup(9, Spells(["GreaterRestoration"], ["MassCureWounds"])));

            var armor = FindUnlock(life, "ProficiencyDomainLifeArmor");

            if (armor != null)
            {
                GetOrCreateSwap(life).Only2014.Add(armor);
            }
        }

        // Oath of Devotion: 2024 oath spells (Zone of Truth and Commune do not exist in the game: Lesser
        // Restoration replaces Zone of Truth and the level 17 Commune is skipped), no Turn the Unholy and no
        // Purity of Spirit
        if (subclassDb.TryGetElement("OathOfDevotion", out var devotion))
        {
            AddAutoPreparedSpellsSwap(
                "OathOfDevotion",
                "AutoPreparedSpells",
                SpellGroup(3, Spells(["ProtectionFromEvilGood"], ["ShieldOfFaith"])),
                SpellGroup(5, Spells(["Aid"], ["ZoneOfTruth", "LesserRestoration"])),
                SpellGroup(9, Spells(["BeaconOfHope"], ["DispelMagic"])),
                SpellGroup(13, Spells(["FreedomOfMovement"], ["GuardianOfFaith"])),
                SpellGroup(17, Spells(["FlameStrike"])));

            foreach (var part in new[] { "TurnUnholy", "PurityOfSpirit" })
            {
                var unlock = FindUnlock(devotion, part);

                if (unlock != null)
                {
                    GetOrCreateSwap(devotion).Only2014.Add(unlock);
                }
            }

            // Smite of Protection (15)
            GetOrCreateSwap(devotion).Only2024.Add(
                new FeatureUnlockByLevel(SubclassEditionPaladin.BuildSmiteOfProtection(), 15));
            // 2024: Smite of Protection (15) and the 2024 Holy Nimbus (20, with its slot restore) replace the
            // 2014 Holy Nimbus
            SubclassEditionPaladin.Build();

            var devotionSwap = GetOrCreateSwap(devotion);
            var holyNimbus2014 = devotion.FeatureUnlocks
                .FirstOrDefault(x => x.FeatureDefinition.Name == "PowerOathOfDevotionHolyNimbus");

            if (holyNimbus2014 != null)
            {
                devotionSwap.Only2014.Add(holyNimbus2014);
            }

            devotionSwap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionPaladin.FeatureSmiteOfProtection, 15));
            devotionSwap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionPaladin.FeatureHolyNimbus2024, 20));
            devotionSwap.Only2024.Add(new FeatureUnlockByLevel(SubclassEditionPaladin.FeatureHolyNimbusRestore2024, 20));
        }
    }

    // Oath of the Ancients: no Turn the Faithless, and an Aura of Warding with Necrotic, Psychic and Radiant
    // Resistance. Nature's Wrath (single target) and Elder Champion are still the 2014 versions
    private static void BuildAncientsSwap()
    {
        if (!DatabaseRepository.GetDatabase<CharacterSubclassDefinition>().TryGetElement("OathOfAncients", out var ancients))
        {
            return;
        }

        var swap = GetOrCreateSwap(ancients);

        foreach (var (feature2014, feature2024) in new[]
                 {
                     (Subclasses.OathOfAncients.PowerAuraWardingFeature, Subclasses.OathOfAncients.PowerAuraWarding2024),
                     (Subclasses.OathOfAncients.PowerAuraWarding18Feature,
                         Subclasses.OathOfAncients.PowerAuraWarding182024)
                 })
        {
            var unlock = ancients.FeatureUnlocks.FirstOrDefault(x => x.FeatureDefinition == feature2014);

            if (unlock == null)
            {
                continue;
            }

            swap.Only2014.Add(unlock);
            swap.Only2024.Add(new FeatureUnlockByLevel(feature2024, unlock.Level));
        }

        var turnFaithless = ancients.FeatureUnlocks
            .FirstOrDefault(x => x.FeatureDefinition == Subclasses.OathOfAncients.PowerTurnFaithlessFeature);

        if (turnFaithless != null)
        {
            swap.Only2014.Add(turnFaithless);
        }

        // 2024 oath spells. Speak with Animals, Plant Growth, Commune with Nature and Tree Stride do not exist in the
        // game: Animal Friendship, Spirit Guardians, Mass Cure Wounds and Insect Plague (same levels) replace them
        AddAutoPreparedSpellsSwap(
            "OathOfAncients",
            "AutoPreparedSpells",
            SpellGroup(3, Spells(["EnsnaringStrike"], ["SpeakWithAnimals", "AnimalFriendship"])),
            SpellGroup(5, Spells(["MistyStep"], ["Moonbeam", "MoonBeam"])),
            SpellGroup(9, Spells(["PlantGrowth", "SpiritGuardians"], ["ProtectionFromEnergy"])),
            SpellGroup(13, Spells(["IceStorm"], ["Stoneskin"])),
            SpellGroup(17, Spells(["CommuneWithNature", "MassCureWounds"], ["TreeStride", "InsectPlague"])));

        // Nature's Wrath (each creature within 15 feet), Undying Sentinel (also heals) and Elder Champion
        ReplaceUnlock(swap, ancients, "PowerOathOfAncientsNaturesWrath", Subclasses.OathOfAncients.PowerNaturesWrath2024);
        ReplaceUnlock(swap, ancients, "DamageAffinityOathOfAncientsUndyingSentinel",
            Subclasses.OathOfAncients.FeatureUndyingSentinel2024);
        ReplaceUnlock(swap, ancients, "PowerOathOfAncientsElderChampion", Subclasses.OathOfAncients.PowerElderChampion2024);
        swap.Only2024.Add(new FeatureUnlockByLevel(Subclasses.OathOfAncients.PowerElderChampionRestore2024, 20));
        swap.Only2024.Add(new FeatureUnlockByLevel(Subclasses.OathOfAncients.FeatureSetSwiftSpells2024, 20));
    }

    private static void Apply2024Champion(bool is2024)
    {
        Main.Settings.EnableMartialChampion2024 = is2024;
        Tabletop2024Context.SwitchMartialChampion();
    }

    private static void Apply2024Abjurer(bool is2024)
    {
        Main.Settings.SwapAbjurationSavant = is2024;
        Subclasses.WizardAbjuration.SwapSavantAndSavant2024();
        Subclasses.WizardAbjuration.SwapImprovedAbjurationAndSpellBreaker(is2024);
    }

    private static void Apply2024Draconic(bool is2024)
    {
        Main.Settings.EnableSorcererDraconicBloodlineAC2024 = is2024;
        Tabletop2024Context.SwitchSorcererDraconicBloodlineAC();
    }

    private static void Apply2024Evoker(bool is2024)
    {
        Main.Settings.SwapEvocationSavant = is2024;
        Main.Settings.SwapEvocationPotentCantripAndSculptSpell = is2024;
        Subclasses.WizardEvocation.SwapSavantAndSavant2024();
        Subclasses.WizardEvocation.SwapEvocationPotentCantripAndSculptSpell();
    }
}
