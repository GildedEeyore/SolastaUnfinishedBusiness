using System.Collections;
using JetBrains.Annotations;

namespace SolastaUnfinishedBusiness.Interfaces;

// notifies the features of any creature (including the downed one) on the side of a creature that an enemy reduced to
// 0 hit points
public interface IOnSideAllyReducedToZeroHp
{
    [UsedImplicitly]
    public IEnumerator HandleSideAllyReducedToZeroHp(
        GameLocationCharacter attacker,
        GameLocationCharacter downedCreature,
        GameLocationCharacter owner);
}
