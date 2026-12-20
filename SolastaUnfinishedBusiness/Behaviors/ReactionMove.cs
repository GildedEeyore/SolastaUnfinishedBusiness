using System.Collections;
using SolastaUnfinishedBusiness.Api.GameExtensions;
using SolastaUnfinishedBusiness.Builders;
using SolastaUnfinishedBusiness.Builders.Features;
using SolastaUnfinishedBusiness.Interfaces;
using SolastaUnfinishedBusiness.Models;
using TA;
using static RuleDefinitions;

namespace SolastaUnfinishedBusiness.Behaviors;

// Lets a character pick a position with the cursor and move there without provoking Opportunity Attacks, up to its Speed
// or half of it. The game has no reaction that moves a creature, so this is built from the same pieces as the 2024
// Second Wind step (CampaignsContext-style cursor selection, a targeting power with IFilterTargetingPosition) and the
// Warlord's Strategic Reposition (disengaging condition, resetting the used moves and a tactical move action).
// Used by the Inspiring Movement and Mantle of Inspiration (bards) and the Telekinetic Movement (Psi Warrior).
internal static class ReactionMove
{
    private static FeatureDefinitionPower _powerTargeting;
    private static bool _halfSpeed;

    private static FeatureDefinitionPower PowerTargeting =>
        _powerTargeting ??= FeatureDefinitionPowerBuilder
            .Create("PowerReactionMoveTargeting")
            .SetGuiPresentationNoContent(true)
            .SetShowCasting(false)
            .SetEffectDescription(
                EffectDescriptionBuilder
                    .Create()
                    .SetDurationData(DurationType.Round)
                    .SetTargetingData(Side.All, RangeType.Distance, 12, TargetType.Position)
                    .Build())
            .AddCustomSubFeatures(ModifyPowerVisibility.Hidden, new FilterTargetingPositionReactionMove())
            .AddToDB();

    // the character picks a position (up to its Speed or half of it) and moves without provoking Opportunity Attacks
    internal static IEnumerator Move(GameLocationCharacter mover, bool halfSpeed)
    {
        var rulesetMover = mover.RulesetCharacter;

        // selections can't be offered in multiplayer while an action is executing
        if (Global.IsMultiplayer || rulesetMover is not { IsDeadOrDyingOrUnconscious: false })
        {
            yield break;
        }

        _halfSpeed = halfSpeed;

        var implementationService = ServiceRepository.GetService<IRulesetImplementationService>();
        var usablePower = PowerProvider.Get(PowerTargeting, rulesetMover);
        var actionParams = new CharacterActionParams(mover, ActionDefinitions.Id.PowerNoCost)
        {
            RulesetEffect = implementationService.InstantiateEffectPower(rulesetMover, usablePower, true)
        };
        var cursorService = ServiceRepository.GetService<ICursorService>();

        CampaignsContext.ResetCamera();
        cursorService.ActivateCursor<CursorLocationSelectPosition>(actionParams);

        var position = mover.LocationPosition;

        while (cursorService.CurrentCursor is CursorLocationSelectPosition cursorLocationSelectPosition)
        {
            position = cursorLocationSelectPosition.hasValidPosition
                ? cursorLocationSelectPosition.HoveredLocation
                : mover.LocationPosition;

            yield return null;
        }

        if (position == mover.LocationPosition)
        {
            yield break;
        }

        rulesetMover.InflictCondition(
            ConditionDisengaging,
            DurationType.Round,
            0,
            TurnOccurenceType.EndOfTurn,
            // all disengaging in game is set under TagCombat (why?)
            AttributeDefinitions.TagCombat,
            rulesetMover.Guid,
            rulesetMover.CurrentFaction.Name,
            1,
            ConditionDisengaging,
            0,
            0,
            0);

        mover.UsedTacticalMoves = 0;
        mover.UsedTacticalMovesChanged?.Invoke(mover);
        mover.MyExecuteActionTacticalMove(position);
    }

    private sealed class FilterTargetingPositionReactionMove : IFilterTargetingPosition
    {
        public IEnumerator ComputeValidPositions(CursorLocationSelectPosition cursorLocationSelectPosition)
        {
            cursorLocationSelectPosition.validPositionsCache.Clear();

            var actingCharacter = cursorLocationSelectPosition.ActionParams.ActingCharacter;
            var positioningService = ServiceRepository.GetService<IGameLocationPositioningService>();
            var maxTacticalMoves = _halfSpeed
                ? (actingCharacter.MaxTacticalMoves + 1) / 2 // half-rounded up
                : actingCharacter.MaxTacticalMoves;
            var boxInt = new BoxInt(actingCharacter.LocationPosition, int3.zero, int3.zero);

            if (Main.Settings.EnableForceAllyMovementAllowsFlight) { boxInt.Inflate(maxTacticalMoves); }
            else { boxInt.Inflate(maxTacticalMoves, 0, maxTacticalMoves); }

            foreach (var position in boxInt.EnumerateAllPositionsWithin())
            {
                if (int3.Distance(cursorLocationSelectPosition.centerPosition, position) > (double)maxTacticalMoves ||
                    !positioningService.CanPlaceCharacter(
                        actingCharacter, position, CellHelpers.PlacementMode.Station) ||
                    !positioningService.CanCharacterStayAtPosition_Floor(
                        actingCharacter, position,
                        onlyCheckCellsWithRealGround: Main.Settings.EnableForceAllyMovementAllowsFlight))
                {
                    continue;
                }

                cursorLocationSelectPosition.validPositionsCache.Add(position);

                if (cursorLocationSelectPosition.stopwatch.Elapsed.TotalMilliseconds > 0.5)
                {
                    yield return null;
                }
            }
        }
    }
}
