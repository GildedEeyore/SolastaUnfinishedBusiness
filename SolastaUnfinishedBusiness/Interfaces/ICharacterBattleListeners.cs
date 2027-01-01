using System.Collections;
using System.Linq;
using JetBrains.Annotations;
using SolastaUnfinishedBusiness.Api;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Models;
using SolastaUnfinishedBusiness.Spells;

namespace SolastaUnfinishedBusiness.Interfaces;

public interface ICharacterBeforeTurnStartListener
{
    void OnCharacterBeforeTurnStarted(GameLocationCharacter locationCharacter);
}

public interface ICharacterTurnStartListener
{
    void OnCharacterTurnStarted(GameLocationCharacter locationCharacter);
}

public interface IOtherCharacterTurnStartedListener
{
    void OnOtherCharacterTurnStarted(GameLocationCharacter owner, GameLocationCharacter starter);
}

public interface IOtherCharacterTurnEndedListener
{
    void OnOtherCharacterTurnEnded(GameLocationCharacter owner, GameLocationCharacter ender);
}

public interface ICharacterBeforeTurnEndListener
{
    void OnCharacterBeforeTurnEnded(GameLocationCharacter locationCharacter);
}

public interface IInitiativeEndListener
{
    IEnumerator OnInitiativeEnded(GameLocationCharacter locationCharacter);
}

public interface ICharacterBattleStartedListener
{
    [UsedImplicitly]
    void OnCharacterBattleStarted(GameLocationCharacter locationCharacter, bool surprise);
}

public interface ICharacterBattleEndedListener
{
    void OnCharacterBattleEnded(GameLocationCharacter locationCharacter);
}

public static class CharacterBattleListenersPatch
{
    /**
     * Patch implementation
     * notifies custom features before that character's combat turn has starter
     */
    public static void OnCharacterBeforeTurnStarted(GameLocationCharacter locationCharacter)
    {
        if (locationCharacter.destroying || locationCharacter.destroyedBody)
        {
            return;
        }

        var rulesetCharacter = locationCharacter.RulesetCharacter;

        if (rulesetCharacter == null)
        {
            return;
        }

        foreach (var listener in rulesetCharacter.GetSubFeaturesByType<ICharacterBeforeTurnStartListener>())
        {
            listener.OnCharacterBeforeTurnStarted(locationCharacter);
        }
    }

    /**
     * Patch implementation
     * notifies custom features that character's combat turn has starter
     */
    public static void OnCharacterTurnStarted(GameLocationCharacter locationCharacter)
    {
        if (locationCharacter.destroying || locationCharacter.destroyedBody)
        {
            return;
        }

        if (locationCharacter.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } rulesetCharacter)
        {
            return;
        }

        //PATCH: supports EnableMonkMartialArts2024
        if (Main.Settings.EnableMonkMartialArts2024 &&
            rulesetCharacter.GetClassLevel(DatabaseHelper.CharacterClassDefinitions.Monk) > 0)
        {
            rulesetCharacter.InflictCondition(
                "ConditionMonkMartialArtsUnarmedStrikeBonus",
                RuleDefinitions.DurationType.Round,
                0,
                RuleDefinitions.TurnOccurenceType.EndOfTurn,
                AttributeDefinitions.TagEffect,
                rulesetCharacter.Guid,
                rulesetCharacter.CurrentFaction.Name,
                1,
                "ConditionMonkMartialArtsUnarmedStrikeBonus",
                0,
                0,
                0);
        }

        //PATCH: supports Summon Undead Putrid spirit's Festering Aura
        SpellBuilders.HandleSummonUndeadFesteringAura(locationCharacter);

        //PATCH: supports Conjure Animals (2024) spectral pack
        Tabletop2024Context.HandleConjureAnimalsPack(locationCharacter);

        //PATCH: supports Oath of Vengeance Avenging Angel's Frightful Aura
        Subclasses.OathOfVengeance.HandleFrightfulAura(locationCharacter);

        foreach (var listener in rulesetCharacter.GetSubFeaturesByType<ICharacterTurnStartListener>())
        {
            listener.OnCharacterTurnStarted(locationCharacter);
        }

        // notifies the other contenders that this character starts its turn
        if (Gui.Battle == null)
        {
            return;
        }

        foreach (var other in Gui.Battle.AllContenders.Where(x => x != locationCharacter).ToList())
        {
            if (other.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } rulesetOther)
            {
                continue;
            }

            foreach (var listener in rulesetOther.GetSubFeaturesByType<IOtherCharacterTurnStartedListener>())
            {
                listener.OnOtherCharacterTurnStarted(other, locationCharacter);
            }
        }
    }

    /**
     * Patch implementation
     * notifies custom features that character's combat turn has ended
     */
    public static void OnCharacterTurnEnded(GameLocationCharacter locationCharacter)
    {
        if (locationCharacter.destroying || locationCharacter.destroyedBody)
        {
            return;
        }

        if (locationCharacter.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } rulesetCharacter)
        {
            return;
        }

        var listeners = rulesetCharacter.GetSubFeaturesByType<ICharacterBeforeTurnEndListener>();

        foreach (var listener in listeners)
        {
            listener.OnCharacterBeforeTurnEnded(locationCharacter);
        }

        // notifies the other contenders that this character ends its turn
        var battle = Gui.Battle;

        if (battle == null)
        {
            return;
        }

        foreach (var other in battle.AllContenders.Where(x => x != locationCharacter).ToList())
        {
            if (other.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } rulesetOther)
            {
                continue;
            }

            foreach (var listener in rulesetOther.GetSubFeaturesByType<IOtherCharacterTurnEndedListener>())
            {
                listener.OnOtherCharacterTurnEnded(other, locationCharacter);
            }
        }
    }

    /**
     * Patch implementation
     * notifies custom features that character's combat has starter
     */
    public static void OnCharacterBattleStarted(GameLocationCharacter locationCharacter, bool surprise)
    {
        if (locationCharacter.destroying || locationCharacter.destroyedBody)
        {
            return;
        }

        if (locationCharacter.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } rulesetCharacter)
        {
            return;
        }

        var listeners = rulesetCharacter.GetSubFeaturesByType<ICharacterBattleStartedListener>();

        foreach (var listener in listeners)
        {
            listener.OnCharacterBattleStarted(locationCharacter, surprise);
        }
    }

    /**
     * Patch implementation
     * notifies custom features that character's combat has ended
     */
    public static void OnCharacterBattleEnded(GameLocationCharacter locationCharacter)
    {
        if (locationCharacter.destroying || locationCharacter.destroyedBody)
        {
            return;
        }

        if (locationCharacter.RulesetCharacter is not { IsDeadOrDyingOrUnconscious: false } rulesetCharacter)
        {
            return;
        }

        var listeners = rulesetCharacter.GetSubFeaturesByType<ICharacterBattleEndedListener>();

        foreach (var listener in listeners)
        {
            listener.OnCharacterBattleEnded(locationCharacter);
        }
    }
}
