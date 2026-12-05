using ReBot.Main.AI.State.Spacial;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.Decision.Abilities;

internal struct SearchRoom(BotRef botRef)
{
    Vector3 playerPosition = botRef.Value.PlayerStore.Position;

    NativeHashMap<int, float> roomLastVisitTime = botRef.Value.RoomStore.RoomLastVisitTime;

    NativeList<int> roomConnectionEnterInstanceIds = botRef.Value.RoomStore.RoomConnectionToInstanceIds;
    NativeList<Vector3> roomConnectionEnterPositions = botRef.Value.RoomStore.RoomConnectionToEnterPositions;
    NativeList<Vector3> roomConnectionExitPositions = botRef.Value.RoomStore.RoomConnectionFromExitPositions;
    NativeList<Vector3> roomConnectionWithinPositions = botRef.Value.RoomStore.RoomConnectionFromWithinPositions;
    NativeList<bool> roomConnectionIsElevations = botRef.Value.RoomStore.RoomConnectionIsElevations;

    NativeHashMap<Vector3, ObstacleRef> obstaclesByTarget = botRef.Value.ObstacleStore.ObstaclesByTarget;
    NativeList<Vector3> obstaclePositions = ObstacleStore.ObstaclePositions;

    NativeReference<(bool, Vector3)> moveToPositionRef = botRef.Value.MovementStore.MoveToPositionRef;

    public void Impacting(NativeList<ImpactingAction> impactingActions)
    {
        for (var roomConnectionIdx = 0; roomConnectionIdx < roomConnectionEnterInstanceIds.Length; roomConnectionIdx++)
        {
            var roomEnterPosition = roomConnectionEnterPositions[roomConnectionIdx];

            var cost = 0f;
            if (!roomConnectionIsElevations[roomConnectionIdx])
            {
                cost += !obstaclesByTarget.TryGetValue(roomEnterPosition, out var obstacleRef)
                    ? Vector3.Distance(roomEnterPosition, roomConnectionExitPositions[roomConnectionIdx])
                    : Vector3.Distance(roomEnterPosition, obstaclePositions[obstacleRef.Idx]);
            }
            else
            {
                cost += !obstaclesByTarget.TryGetValue(roomEnterPosition, out var obstacleRef)
                    ? 5f
                    : 0f;
            }

            var multiplier = 10f; // cost multiplier is odds of seeing enemies
            multiplier += roomLastVisitTime.TryGetValue(roomConnectionEnterInstanceIds[roomConnectionIdx], out var time)
                ? 1f / ((Time.time - time) / 300f) // 300 secs = 5 mins
                : 0f;

            impactingActions.Add(cost, multiplier, ActionEnum.Searches | ActionEnum.Room, roomConnectionIdx);
        }
    }

    public void Enabling(int roomConnectionIdx, NativeList<BeliefRef> beliefsToEnable)
    {
        var withinRadiusSqr = Vector3.SqrMagnitude(roomConnectionWithinPositions[roomConnectionIdx] - roomConnectionExitPositions[roomConnectionIdx]) + Mathf.Pow(1f, 2f);
        var roomExitIsWithin = Vector3.SqrMagnitude(roomConnectionWithinPositions[roomConnectionIdx] - playerPosition) < withinRadiusSqr;

        if (roomExitIsWithin)
        {
            var roomEnterPosition = roomConnectionEnterPositions[roomConnectionIdx];
            if (!obstaclesByTarget.TryGetValue(roomEnterPosition, out var obstacleRef))
            {
                moveToPositionRef.Value = (true, roomEnterPosition);
            }
            else
            {
                beliefsToEnable.Add(new(BeliefEnum.UnobstructingObstacle, obstacleRef.Idx));
            }
        }
        else
        {
            beliefsToEnable.Add(new(BeliefEnum.WithinRoomExit, roomConnectionIdx));
        }
    }
}
