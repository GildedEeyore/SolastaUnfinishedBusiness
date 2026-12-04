namespace SolastaUnfinishedBusiness.Interfaces;

// called after a healing form restored hit points to a target
internal interface IHealingAppliedByMe
{
    void OnHealingApplied(
        RulesetCharacter healer,
        RulesetCharacter target,
        int healedAmount,
        RulesetEffect activeEffect);
}
