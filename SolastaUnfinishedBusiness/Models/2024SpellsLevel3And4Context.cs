using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// Spell edition: the 2014 and 2024 rules of the level 3 and 4 spells, switched by SpellEditionContext.
public static partial class Tabletop2024Context
{
    private static string _counterspellDescription2014;

    private static void LoadOneDndLevel3And4Spells()
    {
        _counterspellDescription2014 = SpellDefinitions.Counterspell.GuiPresentation.Description;
    }

    private static void SwitchSpellEditionLevel3And4()
    {
        SwitchOneDndSpellCounterspell();
    }

    //
    // Counterspell: the creature casting the spell makes a Constitution saving throw against your spell save DC.
    // The resolution itself lives in CharacterActionCastSpellPatcher.CounterEffectAction_Patch.
    //

    private static void SwitchOneDndSpellCounterspell()
    {
        SpellDefinitions.Counterspell.GuiPresentation.description = SpellEditionContext.Uses2024
            ? "Spell/&Counterspell2024Description"
            : _counterspellDescription2014;
    }
}
