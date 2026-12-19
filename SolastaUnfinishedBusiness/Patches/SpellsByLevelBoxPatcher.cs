using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Models;

namespace SolastaUnfinishedBusiness.Patches;

[UsedImplicitly]
public static class SpellsByLevelBoxPatcher
{
    [HarmonyPatch(typeof(SpellsByLevelBox), nameof(SpellsByLevelBox.Bind))]
    [SuppressMessage("Minor Code Smell", "S101:Types should be named in PascalCase", Justification = "Patch")]
    [UsedImplicitly]
    public static class Bind_Patch
    {
        [UsedImplicitly]
        public static void Prefix(RulesetCharacter caster, List<SpellDefinition> spells)
        {
            //PATCH: a 2024 Moon druid in Wild Shape form can only cast the Circle of the Moon spells
            if (SubclassEditionDruid.GetWildShapeCastableSpells(caster) is { } allowed)
            {
                spells?.RemoveAll(x => !allowed.Contains(x));
            }
        }
    }
}
