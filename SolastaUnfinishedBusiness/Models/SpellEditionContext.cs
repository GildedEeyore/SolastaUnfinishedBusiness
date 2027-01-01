using System.Collections.Generic;
using SolastaUnfinishedBusiness.Classes;

namespace SolastaUnfinishedBusiness.Models;

// Spell edition modes: 2014 only, 2024 only, or 2024 plus the 2014 spells that have no 2024 version.
//
// Every spell falls in one of three groups:
//  - swappable: one definition whose rules are switched between the 2014 and the 2024 text by the mode
//    (see Tabletop2024Context.SwitchSpellEdition), so known and prepared spells stay valid in every mode
//  - 2024 only: new in the 2024 rules, hidden from the spell lists in 2014 mode
//  - 2014 only: dropped from the 2024 Player's Handbook, hidden from the spell lists in 2024 only mode
internal static class SpellEditionContext
{
    internal const int Mode2014 = 0;
    internal const int Mode2024 = 1;
    internal const int ModeMixed = 2;

    // spells that exist only in the 2024 rules (new in the 2024 Player's Handbook)
    private static readonly HashSet<string> Spells2024 =
    [
        "AlustrielsMooncloak",
        "AstralFlood",
        "Backlash",
        "BladeOfDisaster",
        "BleedingDarkness",
        "BuzzingBee",
        "CacophonicShield",
        "ChillingFog",
        "ConjureTools",
        "ConjureWoodlandBeings",
        "DeathArmor",
        "Dirge",
        "Doomtide",
        "EctoplasmicTrail",
        "EgoWhip",
        "ElminstersEffulgentSpheres",
        "ElminstersElusion",
        "EnemiesAbound",
        "GreaterPsionicBlast",
        "HolyStarOfMystra",
        "InsidiousRhythm",
        "IntellectFortress",
        "LaeralsSilverLance",
        "LifeInversionField",
        "LifeSiphon",
        "MentalPrison",
        "PsychicLance",
        "PsychicScream",
        "SearingOrb",
        "SimbulsSynostodweomer",
        "SongalsElementalSuffusion",
        "SorcerousBurst",
        "SpellfireFlare",
        "SpellfireStorm",
        "SummonAstralEntity",
        "SylunesViper",
        "TelekineticCrush",
        "TelekineticFling",
        "ThoughtForm",
        "VoidStar",
        "Wardaway"
    ];

    // 2014 spells from other books that the 2024 Player's Handbook doesn't include
    private static readonly HashSet<string> Spells2014 =
    [
        "BoomingBlade",
        "ConjureGoblinoids",
        "CreateBonfire",
        "EnduringSting",
        "Infestation",
        "LightningLure",
        "MagicStone",
        "PsionicBlast",
        "PrimalSavagery",
        "ResonatingStrike",
        "SwordStorm"
    ];

    internal static int Mode => Main.Settings.SpellEditionMode;

    internal static bool Uses2024 => Mode != Mode2014;

    internal static bool IsAvailable(string spellName)
    {
        if (Spells2024.Contains(spellName))
        {
            return Mode != Mode2014;
        }

        if (Spells2014.Contains(spellName))
        {
            return Mode != Mode2024;
        }

        return true;
    }

    internal static bool IsEditionSpecific(string spellName)
    {
        return Spells2024.Contains(spellName) || Spells2014.Contains(spellName);
    }

    // applies the current mode: swappable spells and the availability of the edition specific ones
    internal static void Refresh()
    {
        Tabletop2024Context.SwitchSpellEdition();
        SpellsContext.RefreshSpellEditionAvailability();
        SmiteSpells2024Context.SwitchSmiteSpells();

        // the Psion class and its spells are 2024 content
        if (PsionClass.Class != null)
        {
            PsionClass.Class.GuiPresentation.hidden = !Uses2024;
        }
    }
}
