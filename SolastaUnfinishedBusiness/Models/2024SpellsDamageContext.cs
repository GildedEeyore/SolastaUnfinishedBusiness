using System.Collections.Generic;
using System.Linq;
using static SolastaUnfinishedBusiness.Api.DatabaseHelper;

namespace SolastaUnfinishedBusiness.Models;

// Spell edition: spells whose damage dice changed in the 2024 Player's Handbook
public static partial class Tabletop2024Context
{
    // spell, damage form, 2014 dice number, 2014 die, 2024 dice number, 2024 die
    private static readonly List<(DamageForm Form, int Number2014, RuleDefinitions.DieType Die2014, int Number2024,
        RuleDefinitions.DieType Die2024)> DamageChanges = [];

    private static void LoadOneDndSpellDamageChanges()
    {
        // Inflict Wounds 3d10 -> 2d10
        Add(SpellDefinitions.InflictWounds, null, 2, RuleDefinitions.DieType.D10);

        // Ice Storm: bludgeoning 2d8 -> 2d10 (the cold damage is unchanged)
        Add(SpellDefinitions.IceStorm, RuleDefinitions.DamageTypeBludgeoning, 2, RuleDefinitions.DieType.D10);

        // Circle of Death 8d6 -> 8d8
        Add(SpellDefinitions.CircleOfDeath, null, 8, RuleDefinitions.DieType.D8);

        // Prismatic Spray rays 10d6 -> 12d6
        Add(SpellDefinitions.PrismaticSpray, null, 12, RuleDefinitions.DieType.D6);

        return;

        static void Add(SpellDefinition spell, string damageType, int number, RuleDefinitions.DieType die)
        {
            foreach (var damageForm in spell.EffectDescription.EffectForms
                         .Where(x => x.FormType == EffectForm.EffectFormType.Damage)
                         .Select(x => x.DamageForm)
                         .Where(x => damageType == null || x.DamageType == damageType))
            {
                DamageChanges.Add((damageForm, damageForm.DiceNumber, damageForm.DieType, number, die));
            }
        }
    }

    private static void SwitchSpellEditionDamage()
    {
        var uses2024 = SpellEditionContext.Uses2024;

        foreach (var (form, number2014, die2014, number2024, die2024) in DamageChanges)
        {
            form.DiceNumber = uses2024 ? number2024 : number2014;
            form.DieType = uses2024 ? die2024 : die2014;
        }
    }
}
