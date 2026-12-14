using ReBot.Main.AI.State.Spacial;
using ReBot.Navigation;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.Decision.Abilities;

internal struct SearchRoom(BotRef botRef)
{
    const float StandardRoomConnectionFromExitWithinExtents = NavigationStore.StandardRoomConnectionFromExitWithinExtents;
    const float ElevationRoomConnectionFromExitWithinExtents = NavigationStore.ElevationRoomConnectionFromExitWithinExtents;

    Vector3 playerPosition = botRef.Value.PlayerStore.Position;

    NativeHashMap<EntityId, float> roomLastVisitTime = botRef.Value.RoomStore.RoomLastVisitTime;

    NativeList<EntityId> roomConnectionToInstanceIds = botRef.Value.RoomStore.RoomConnectionToInstanceIds;
    NativeList<Vector3> roomConnectionToEnterPositions = botRef.Value.RoomStore.RoomConnectionToEnterPositions;
    NativeList<Vector3> roomConnectionFromExitPositions = botRef.Value.RoomStore.RoomConnectionFromExitPositions;
    NativeList<Vector3> roomConnectionFromWithinPositions = botRef.Value.RoomStore.RoomConnectionFromWithinPositions;
    NativeList<bool> roomConnectionIsElevations = botRef.Value.RoomStore.RoomConnectionIsElevations;

    NativeHashMap<Vector3, ObstacleRef> obstaclesByTarget = botRef.Value.ObstacleStore.ObstaclesByTarget;
    NativeList<Vector3> obstaclePositions = ObstacleStore.ObstaclePositions;

    NativeReference<(bool, Vector3)> moveToPositionRef = botRef.Value.MovementStore.MoveToPositionRef;

    public void Impacting(NativeList<ImpactingAction> impactingActions)
    {
        for (var roomConnectionIdx = 0; roomConnectionIdx < roomConnectionToInstanceIds.Length; roomConnectionIdx++)
        {
            var roomEnterPosition = roomConnectionToEnterPositions[roomConnectionIdx];

            var cost = 0f;
            if (!roomConnectionIsElevations[roomConnectionIdx])
            {
                cost += !obstaclesByTarget.TryGetValue(roomEnterPosition, out var obstacleRef)
                    ? Vector3.Distance(roomEnterPosition, roomConnectionFromExitPositions[roomConnectionIdx])
                    : Vector3.Distance(roomEnterPosition, obstaclePositions[obstacleRef.Idx]);
            }
            else
            {
                cost += !obstaclesByTarget.TryGetValue(roomEnterPosition, out var obstacleRef)
                    ? 5f
                    : 0f;
            }

            var multiplier = 10f; // cost multiplier is odds of seeing enemies
            multiplier += roomLastVisitTime.TryGetValue(roomConnectionToInstanceIds[roomConnectionIdx], out var time)
                ? 1f / ((Time.time - time) / 300f) // 300 secs = 5 mins
                : 0f;

            impactingActions.Add(cost, multiplier, ActionEnum.Searches | ActionEnum.Room, roomConnectionIdx);
        }
    }

    public void Enabling(int roomConnectionIdx, NativeList<BeliefRef> beliefsToEnable)
    {
        var roomEnterPosition = roomConnectionToEnterPositions[roomConnectionIdx];

        if (!obstaclesByTarget.TryGetValue(roomEnterPosition, out var obstacleRef))
        {
            var withinRadiusExtents = roomConnectionIsElevations[roomConnectionIdx]
                ? ElevationRoomConnectionFromExitWithinExtents
                : StandardRoomConnectionFromExitWithinExtents;
            var withinRadius = Vector3.Distance(roomConnectionFromWithinPositions[roomConnectionIdx], roomConnectionFromExitPositions[roomConnectionIdx]) + withinRadiusExtents;
            var exitIsWithin = Vector3.SqrMagnitude(roomConnectionFromWithinPositions[roomConnectionIdx] - playerPosition) < Mathf.Pow(withinRadius, 2f);

            if (exitIsWithin)
            {
                moveToPositionRef.Value = (true, roomEnterPosition);
            }
            else
            {
                beliefsToEnable.Add(new(BeliefEnum.WithinRoomExit, roomConnectionIdx));
            }
        }
        else
        {
            beliefsToEnable.Add(new(BeliefEnum.UnobstructingObstacle, obstacleRef.Idx));
        }
    }
}
