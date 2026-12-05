namespace SolastaUnfinishedBusiness.Interfaces;

// called from concentration checks that failed, before the outcome is reported
internal interface IModifyConcentrationCheckOutcome
{
    void OnConcentrationCheckFailed(
        RulesetCharacter character,
        int saveDC,
        ref RuleDefinitions.RollOutcome outcome,
        ref int totalRoll,
        ref int modifier);
}
