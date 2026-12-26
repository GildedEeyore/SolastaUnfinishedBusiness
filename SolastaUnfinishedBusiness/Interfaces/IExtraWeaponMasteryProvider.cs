using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Models;

namespace SolastaUnfinishedBusiness.Interfaces;

// features that apply an additional weapon mastery property on top of the one of the weapon being used
public interface IExtraWeaponMasteryProvider
{
    [UsedImplicitly]
    Tabletop2024Context.MasteryProperty[] GetExtraMasteries(RulesetCharacter character, RulesetAttackMode attackMode);
}
