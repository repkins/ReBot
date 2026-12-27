using ReBot.Main.AI.State.Spacial;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.Decision.Abilities.TravelOnElevator;

internal struct TravelOnElevator(BotRef botRef)
{
    Vector3 playerPosition = botRef.Value.PlayerStore.Position;

    NativeList<ObstacleRef> elevationTravelObstacles = ObstacleStore.ElevationTravelObstacles;
    NativeList<Vector3> elevationTravelChamberPositions = ObstacleStore.ElevationTravelChamberPositions;
    NativeList<Vector3> elevationTravelInteractPositions = ObstacleStore.ElevationTravelInteractPositions;
    NativeList<bool> elevationTravelInteractAbles = ObstacleStore.ElevationTravelInteractAbles;

    NativeReference<(bool, Vector3)> interactPositionRef = botRef.Value.InteractionStore.InteractWithPositionRef;
    NativeReference<(bool, Vector3)> lookAtPositionRef = botRef.Value.MovementStore.LookAtPositionRef;
    NativeReference<(bool, Vector3)> moveToPositionRef = botRef.Value.MovementStore.MoveToPositionRef;

    public bool TryGetElevationIdx(ObstacleRef obstacleRef, out int elevationIdx)
    {
        if (elevationTravelObstacles.IndexOf(obstacleRef) is var resultElevationIdx && resultElevationIdx > -1)
        {
            elevationIdx = resultElevationIdx;
            return true;
        }

        elevationIdx = default;
        return false;
    }

    public void Impacting(int elevationIdx, NativeList<ImpactingAction> impactingActions)
    {
        var cost = 5f;

        impactingActions.Add(cost, ActionEnum.TravelsOn | ActionEnum.Elevator, elevationIdx);
    }

    public void Enabling(int elevationIdx, NativeList<BeliefRef> beliefsToEnable)
    {
        var chamberPosition = elevationTravelChamberPositions[elevationIdx];
        var interactPosition = elevationTravelInteractPositions[elevationIdx];

        var chamberWithinRange = Vector3.Distance(chamberPosition with { y = interactPosition.y }, interactPosition) - 1.5f;

        var relPosToChamber = elevationTravelChamberPositions[elevationIdx] - playerPosition;
        var playerToChamberDistYAligned = relPosToChamber.MagnitudeIgnoreY();
        if (playerToChamberDistYAligned < chamberWithinRange)
        {
            if (Vector3.Distance(interactPosition, playerPosition) < 2f)
            {
                lookAtPositionRef.Value = (true, interactPosition);

                if (elevationTravelInteractAbles[elevationIdx])
                {
                    interactPositionRef.Value = (true, interactPosition);
                }
            }
            else
            {
                moveToPositionRef.Value = (true, interactPosition);
            }
        }
        else
        {
            moveToPositionRef.Value = (true, chamberPosition);
        }
    }
}
