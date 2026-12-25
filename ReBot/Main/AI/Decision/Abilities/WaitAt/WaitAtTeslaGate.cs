using Interactables.Interobjects.DoorUtils;
using ReBot.Main.AI.State.Spacial;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.Decision.Abilities.WaitAt;

internal struct WaitAtTeslaGate(BotRef botRef)
{
    Vector3 playerPosition = botRef.Value.PlayerStore.Position;

    NativeList<Vector3> obstaclePositions = ObstacleStore.ObstaclePositions;
    NativeList<ObstacleRef> teslaGateObstacles = ObstacleStore.TeslaGateObstacles;
    NativeList<Bounds> teslaGatePassageBounds = ObstacleStore.TeslaGatePassageBounds;

    NativeReference<(bool, Vector3)> lookAtPositionRef = botRef.Value.MovementStore.LookAtPositionRef;

    public bool TryGetTeslaGateIdx(ObstacleRef obstacleRef, out int teslaGateIdx)
    {
        if (teslaGateObstacles.IndexOf(obstacleRef) is var resultTeslaGateIdx && resultTeslaGateIdx > -1)
        {
            teslaGateIdx = resultTeslaGateIdx;
            return true;
        }

        teslaGateIdx = default;
        return false;
    }

    public void Impacting(int teslaGateIdx, NativeList<ImpactingAction> impactingActions)
    {
        var cost = 0.5f;

        impactingActions.Add(cost, ActionEnum.WaitsAt | ActionEnum.TeslaGate, teslaGateIdx);
    }

    public void Enabling(int teslaGateIdx, NativeList<BeliefRef> beliefsToEnable)
    {
        var obstacleIdx = teslaGateObstacles[teslaGateIdx].Idx;
        var teslaGateBounds = teslaGatePassageBounds[teslaGateIdx];

        if (teslaGateBounds.Contains(playerPosition))
        {
            var teslaGatePosition = obstaclePositions[obstacleIdx];
            lookAtPositionRef.Value = (true, teslaGatePosition);
        }
        else
        {
            beliefsToEnable.Add(new(BeliefEnum.WithinTeslaGate, obstacleIdx));
        }
    }
}
