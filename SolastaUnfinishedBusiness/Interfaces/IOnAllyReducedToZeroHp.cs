using System.Collections;
using JetBrains.Annotations;

namespace SolastaUnfinishedBusiness.Interfaces;

// Triggers on the owner when the owner or any ally within 60 feet of the owner is reduced to 0 hit points
public interface IOnAllyReducedToZeroHp
{
    [UsedImplicitly]
    public IEnumerator HandleAllyReducedToZeroHp(
        GameLocationCharacter attacker,
        GameLocationCharacter downedCreature,
        GameLocationCharacter owner,
        RulesetAttackMode attackMode,
        RulesetEffect activeEffect);
}
using System.Collections;
using JetBrains.Annotations;

namespace SolastaUnfinishedBusiness.Interfaces;

// notifies the features of any creature (including the downed one) on the side of a creature that an enemy reduced to
// 0 hit points
public interface IOnAllyReducedToZeroHp
{
    [UsedImplicitly]
    public IEnumerator HandleAllyReducedToZeroHp(
        GameLocationCharacter attacker,
        GameLocationCharacter downedCreature,
        GameLocationCharacter owner);
}
