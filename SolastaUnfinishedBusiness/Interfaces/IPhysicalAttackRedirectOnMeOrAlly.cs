using System.Collections;
using JetBrains.Annotations;

namespace SolastaUnfinishedBusiness.Interfaces;

// called before a ranged weapon attack is resolved. The implementation may replace the first target of the action
public interface IPhysicalAttackRedirectOnMeOrAlly
{
    [UsedImplicitly]
    IEnumerator OnPhysicalAttackRedirectOnMeOrAlly(
        GameLocationBattleManager battleManager,
        CharacterAction action,
        GameLocationCharacter attacker,
        GameLocationCharacter defender,
        GameLocationCharacter helper,
        RulesetAttackMode attackMode);
}
