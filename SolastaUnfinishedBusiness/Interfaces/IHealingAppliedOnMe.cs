namespace SolastaUnfinishedBusiness.Interfaces;

// called after a healing form restored hit points to the character that has the feature
internal interface IHealingAppliedOnMe
{
    void OnHealingAppliedOnMe(RulesetCharacter healer, RulesetCharacter target, int healedAmount);
}
