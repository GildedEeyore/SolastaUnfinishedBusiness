namespace SolastaUnfinishedBusiness.Interfaces;

// filters the targets of any spell or power the character holding the feature is casting
public interface IFilterTargetingByCaster
{
    public bool IsValid(CursorLocationSelectTarget cursor, GameLocationCharacter caster, GameLocationCharacter target);
}
